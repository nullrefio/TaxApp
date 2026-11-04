import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { FilerRole } from '@core/api/api.types';
import { ReturnDraftStore, SavingsEntry } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { savingsWarnings, wagesForIra } from './savings-checks';

const money = [Validators.required, Validators.min(0), Validators.max(100_000_000)];

/** IRA contributions (deduction and Saver's Credit) per person, and student loan interest for the return. */
@Component({
  selector: 'app-savings-step',
  imports: [ReactiveFormsModule, StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>IRA and student loans</h2>
      <p class="hint">
        Skip anything that does not apply. Contributions are for {{ store.taxReturn()?.taxYear }}, including
        those you make by the filing deadline. Plan contributions from your paycheck (W-2 box 12) are
        already counted for the retirement savings credit.
      </p>
      <form [formGroup]="form">
        @for (person of people(); track person.role) {
          <div class="person" [formGroup]="person.form">
            <h3>{{ person.name }}</h3>
            <div class="field">
              <label [for]="person.role + 'trad'">Traditional IRA contributions</label>
              <input [id]="person.role + 'trad'" type="number" min="0" step="1" formControlName="traditional" />
              <span class="hint"
                >Deducted in full when your income allows. A part that cannot be deducted needs Form 8606
                and stops the return.</span
              >
            </div>
            <div class="field">
              <label [for]="person.role + 'roth'">Roth IRA contributions</label>
              <input [id]="person.role + 'roth'" type="number" min="0" step="1" formControlName="roth" />
              <span class="hint">Not deductible, but they count toward the retirement savings credit.</span>
            </div>
            <div class="field">
              <label [for]="person.role + 'dist'">Retirement withdrawals in the last three years</label>
              <input [id]="person.role + 'dist'" type="number" min="0" step="1" formControlName="distributions" />
              <span class="hint"
                >Withdrawals from IRAs and workplace plans in the two years before and the year after
                {{ store.taxReturn()?.taxYear }} (not rollovers) reduce the retirement savings credit.</span
              >
            </div>
          </div>
        }
        <div class="field">
          <label for="loan">Student loan interest you paid in {{ store.taxReturn()?.taxYear }}</label>
          <input id="loan" type="number" min="0" step="1" formControlName="loan" />
          <span class="hint">From Form 1098-E. Up to $2,500 is deducted, less at higher incomes.</span>
        </div>
      </form>
      @for (warning of warnings(); track warning) {
        <div class="banner">{{ warning }}</div>
      }
      <app-step-actions [back]="['../hsa']" [disabled]="form.invalid || store.saving()" (next)="next()" />
    </section>
  `,
})
export class SavingsStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly people = computed(() =>
    (this.store.taxReturn()?.filers ?? []).map((f) => ({
      role: f.role,
      name: f.firstName || (f.role === 'Primary' ? 'You' : 'Your spouse'),
      form: this.fb.group({
        traditional: [f.traditionalIraContribution, money],
        roth: [f.rothIraContribution, money],
        distributions: [f.retirementDistributionsTestingPeriod, money],
      }),
    })),
  );

  protected readonly form = this.fb.group({
    loan: [this.store.taxReturn()?.studentLoanInterest ?? 0, money],
  });

  protected warnings(): string[] {
    const taxReturn = this.store.taxReturn();
    if (!taxReturn) return [];
    return savingsWarnings(
      this.people().map((p) => p.form.getRawValue()),
      wagesForIra(taxReturn),
      taxReturn.filers,
    );
  }

  protected async next(): Promise<void> {
    const byRole: Partial<Record<FilerRole, SavingsEntry>> = {};
    for (const p of this.people()) byRole[p.role] = p.form.getRawValue();
    if (await this.store.saveSavings(byRole, this.form.controls.loan.value))
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'credits']);
  }
}
