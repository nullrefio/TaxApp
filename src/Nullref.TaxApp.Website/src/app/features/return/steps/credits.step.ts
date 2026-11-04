import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { FilerRole } from '@core/api/api.types';
import { EducationEntry, ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { qualifiesForCare, turnedThirteen } from './credits-checks';

const money = [Validators.required, Validators.min(0), Validators.max(100_000_000)];

/** Child care expenses (Form 2441) and college costs (Form 8863), for the people on the return. */
@Component({
  selector: 'app-credits-step',
  imports: [ReactiveFormsModule, StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>Education and child care</h2>
      <p class="hint">
        Skip anything that does not apply. If a W-2 shows dependent care benefits in box 10, this wizard
        cannot prepare the return.
      </p>

      <h3>College costs</h3>
      <p class="hint">
        Use Form 1098-T. Enter the tuition and fees you paid, and any tax-free scholarships or grants that
        covered them. A student claimed as someone else's dependent is left to that person.
      </p>
      @for (person of people(); track person.key) {
        <div class="person" [formGroup]="person.form">
          <h4>{{ person.name }}</h4>
          <div class="field">
            <label [for]="person.key + 'exp'">Tuition and fees paid</label>
            <input [id]="person.key + 'exp'" type="number" min="0" step="1" formControlName="expenses" />
          </div>
          <div class="field">
            <label [for]="person.key + 'aid'">Tax-free scholarships and grants</label>
            <input [id]="person.key + 'aid'" type="number" min="0" step="1" formControlName="assistance" />
          </div>
          <div class="field">
            <label
              ><input type="checkbox" role="switch" formControlName="claimsAotc" /> All of these are true:
              this is the first four years of college, at least half-time for one term, no drug felony
              conviction, and the American Opportunity Credit was claimed for fewer than four years</label
            >
            <span class="hint">If not, the Lifetime Learning Credit is used instead.</span>
          </div>
        </div>
      }

      <h3>Child and dependent care</h3>
      @for (dep of dependents(); track dep.id) {
        <div class="person" [formGroup]="dep.form">
          <h4>{{ dep.name }}</h4>
          <div class="field">
            <label [for]="dep.id + 'exp'">College tuition and fees paid for them</label>
            <input [id]="dep.id + 'exp'" type="number" min="0" step="1" formControlName="expenses" />
          </div>
          <div class="field">
            <label [for]="dep.id + 'aid'">Tax-free scholarships and grants</label>
            <input [id]="dep.id + 'aid'" type="number" min="0" step="1" formControlName="assistance" />
          </div>
          <div class="field">
            <label
              ><input type="checkbox" role="switch" formControlName="claimsAotc" /> First four years, at
              least half-time, no drug felony, and the American Opportunity Credit claimed fewer than four
              years</label
            >
          </div>
          @if (dep.care) {
            <div class="field">
              <label [for]="dep.id + 'care'">Paid for their care so you could work</label>
              <input [id]="dep.id + 'care'" type="number" min="0" step="1" formControlName="care" />
              <span class="hint"
                >Day care, babysitters and day camp, up to $3,000 for one person or $6,000 for two or more,
                and no more than the lower earnings of you and your spouse.</span
              >
            </div>
            @if (dep.thirteen) {
              <div class="banner">
                This child turned 13 during the year. Only care before the birthday counts, which this
                wizard cannot split, so leave this at 0 or use another service.
              </div>
            }
          } @else {
            <p class="hint">Care credit needs a child under 13 (or a disabled dependent) who lived with you more than half the year.</p>
          }
        </div>
      }
      <app-step-actions [back]="['../savings']" [disabled]="invalid() || store.saving()" (next)="next()" />
    </section>
  `,
})
export class CreditsStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly people = computed(() =>
    (this.store.taxReturn()?.filers ?? []).map((f) => ({
      key: f.role,
      role: f.role,
      name: f.firstName || (f.role === 'Primary' ? 'You' : 'Your spouse'),
      form: this.fb.group({
        expenses: [f.educationExpenses, money],
        assistance: [f.educationTaxFreeAssistance, money],
        claimsAotc: f.educationClaimsAotc,
      }),
    })),
  );

  protected readonly dependents = computed(() => {
    const taxReturn = this.store.taxReturn();
    return (taxReturn?.dependents ?? []).map((d) => ({
      id: d.dependentId,
      name: d.firstName,
      care: qualifiesForCare(d, taxReturn!.taxYear),
      thirteen: turnedThirteen(d, taxReturn!.taxYear),
      form: this.fb.group({
        care: [d.dependentCareExpenses, money],
        expenses: [d.educationExpenses, money],
        assistance: [d.educationTaxFreeAssistance, money],
        claimsAotc: d.educationClaimsAotc,
      }),
    }));
  });

  protected invalid(): boolean {
    return this.people().some((p) => p.form.invalid) || this.dependents().some((d) => d.form.invalid);
  }

  protected async next(): Promise<void> {
    const filers: Partial<Record<FilerRole, EducationEntry>> = {};
    for (const p of this.people()) {
      const v = p.form.getRawValue();
      filers[p.role] = { expenses: v.expenses, assistance: v.assistance, claimsAotc: v.claimsAotc };
    }
    const dependents: Record<string, EducationEntry & { care: number }> = {};
    for (const d of this.dependents()) {
      const v = d.form.getRawValue();
      dependents[d.id] = { expenses: v.expenses, assistance: v.assistance, claimsAotc: v.claimsAotc, care: d.care ? v.care : 0 };
    }
    if (await this.store.saveCredits(filers, dependents))
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'extras']);
  }
}
