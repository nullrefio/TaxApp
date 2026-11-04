import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormArray, FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { FilerRole, HsaCoverage, HsaWrite } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { formatDollars } from '@shared/utilities/money';
import { hsaFromForm, hsaWarnings } from './hsa-checks';

const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const money = (name: string) => [Validators.required, Validators.min(0), Validators.max(100_000_000)];

/** Health savings account details (Form 8889), one block per person who has an HSA. */
@Component({
  selector: 'app-hsa-step',
  imports: [ReactiveFormsModule, StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>Health savings account</h2>
      <p class="hint">
        Skip this if nobody in your household has an HSA. Money your employer put in through payroll
        shows on the W-2 in box 12 with code W. It is already left out of your taxable wages, so do not
        enter it again as your own contribution.
      </p>
      @for (person of people(); track person.role) {
        <div class="person" [formGroup]="person.form">
          <h3>{{ person.name }}</h3>
          @if (person.employer > 0) {
            <div class="banner">
              The W-2 shows {{ dollars(person.employer) }} of employer HSA contributions (code W), so
              HSA details are needed.
            </div>
          }
          <div class="field">
            <label
              ><input type="checkbox" role="switch" formControlName="enabled" /> {{ person.name }} had a
              health savings account in {{ store.taxReturn()?.taxYear }}</label
            >
          </div>
          @if (person.form.controls.enabled.value) {
            <div class="field">
              <label [for]="person.role + 'all'">High-deductible health plan coverage for the year</label>
              <select [id]="person.role + 'all'" (change)="setAll(person.form.controls.months, $any($event.target).value)">
                <option value="">Choose…</option>
                <option value="SelfOnly">Self-only, all year</option>
                <option value="Family">Family, all year</option>
                <option value="None">Not covered</option>
              </select>
              <span class="hint">Your plan's Form 1095 or the insurer says which kind you had.</span>
            </div>
            <details>
              <summary>Coverage changed during the year</summary>
              <div class="months" formArrayName="months">
                @for (control of person.form.controls.months.controls; track $index) {
                  <label
                    >{{ monthNames[$index] }}
                    <select [formControlName]="$index">
                      <option value="None">None</option>
                      <option value="SelfOnly">Self-only</option>
                      <option value="Family">Family</option>
                    </select></label
                  >
                }
              </div>
            </details>
            <div class="field">
              <label [for]="person.role + 'personal'">Your own contributions (not through payroll)</label>
              <input [id]="person.role + 'personal'" type="number" min="0" step="1" formControlName="personal" />
              <span class="hint"
                >Deposits you made yourself, including any for the prior year made by April 15. Leave out
                code W amounts.</span
              >
            </div>
            @for (warning of person.warnings(); track warning) {
              <div class="banner">{{ warning }}</div>
            }
            <div class="field">
              <label [for]="person.role + 'dist'">Money taken out of the HSA (Form 1099-SA box 1)</label>
              <input [id]="person.role + 'dist'" type="number" min="0" step="1" formControlName="distributions" />
            </div>
            @if (person.form.controls.distributions.value > 0) {
              <div class="field">
                <label [for]="person.role + 'exp'">Of that, paid for qualified medical expenses</label>
                <input [id]="person.role + 'exp'" type="number" min="0" step="1" formControlName="expenses" />
                <span class="hint">Anything not used for qualified expenses is taxed, with a 20% extra tax before age 65.</span>
              </div>
              <div class="field">
                <label
                  ><input type="checkbox" role="switch" formControlName="disabled" /> Disabled (the 20% extra tax
                  does not apply)</label
                >
              </div>
            }
            @if (bothHaveHsa()) {
              <div class="field">
                <label [for]="person.role + 'share'">Share of the family limit used by {{ person.name }}</label>
                <input [id]="person.role + 'share'" type="number" min="0" max="1" step="0.05" formControlName="share" />
                <span class="hint"
                  >When both spouses have an HSA and one has family coverage, the family limit is split.
                  The two shares must add up to 1.</span
                >
              </div>
            }
          }
        </div>
      }
      @if (shareProblem()) {
        <div class="banner">The two shares of the family limit must add up to 1.</div>
      }
      <app-step-actions
        [back]="['../income']"
        [disabled]="invalid() || store.saving()"
        (next)="next()"
      />
    </section>
  `,
})
export class HsaStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly monthNames = months;
  protected readonly dollars = formatDollars;

  protected readonly people = computed(() => {
    const taxReturn = this.store.taxReturn();
    if (!taxReturn) return [];
    return taxReturn.filers.map((filer) => {
      const hsa = filer.hsa;
      const employer = taxReturn.w2s
        .filter((w) => w.filerRole === filer.role)
        .flatMap((w) => w.box12Entries)
        .filter((e) => e.code === 'W')
        .reduce((sum, e) => sum + e.amount, 0);
      const form = this.fb.group({
        enabled: [!!hsa || employer > 0],
        months: new FormArray(
          Array.from({ length: 12 }, (_, i) => new FormControl<HsaCoverage>(hsa?.monthlyCoverage[i] ?? 'None', { nonNullable: true })),
        ),
        personal: [hsa?.personalContributions ?? 0, money('personal')],
        distributions: [hsa?.distributions ?? 0, money('distributions')],
        expenses: [hsa?.qualifiedExpensesPaid ?? 0, money('expenses')],
        disabled: [hsa?.isDisabled ?? false],
        share: [hsa?.familyLimitShare ?? 0.5, [Validators.required, Validators.min(0), Validators.max(1)]],
      });
      const warnings = () => hsaWarnings(form.controls.personal.value, employer);
      return { role: filer.role as FilerRole, name: `${filer.firstName} ${filer.lastName}`.trim(), form, employer, warnings };
    });
  });

  protected bothHaveHsa(): boolean {
    const p = this.people();
    return p.length === 2 && p.every((x) => x.form.controls.enabled.value);
  }

  protected shareProblem(): boolean {
    if (!this.bothHaveHsa()) return false;
    const total = this.people().reduce((s, p) => s + p.form.controls.share.value, 0);
    return Math.abs(total - 1) > 0.0001;
  }

  protected invalid(): boolean {
    return this.people().some((p) => p.form.invalid) || this.shareProblem() || this.missingCoverage();
  }

  /** A person with an HSA but no covered month cannot contribute, so ask for the coverage. */
  private missingCoverage(): boolean {
    return this.people().some(
      (p) => p.form.controls.enabled.value && p.form.controls.months.value.every((m) => m === 'None'),
    );
  }

  protected setAll(array: FormArray<FormControl<HsaCoverage>>, value: string): void {
    if (value === 'None' || value === 'SelfOnly' || value === 'Family') array.setValue(Array(12).fill(value));
  }

  protected async next(): Promise<void> {
    const byRole: Partial<Record<FilerRole, HsaWrite | null>> = {};
    const both = this.bothHaveHsa();
    for (const p of this.people()) {
      const v = p.form.getRawValue();
      byRole[p.role] = v.enabled
        ? hsaFromForm({
            months: v.months,
            personal: v.personal,
            distributions: v.distributions,
            expenses: v.expenses,
            disabled: v.disabled,
            share: both ? v.share : 0.5,
          })
        : null;
    }
    if (await this.store.saveHsa(byRole))
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'extras']);
  }
}
