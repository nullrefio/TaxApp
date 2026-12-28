import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { FilerRole } from '@core/api/api.types';
import { ReturnDraftStore, SavingsEntry } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { YesNo } from '@shared/components/yes-no.component';
import { savingsWarnings, wagesForIra } from './savings-checks';

const money = [Validators.required, Validators.min(0), Validators.max(100_000_000)];

/** IRA contributions (deduction and Saver's Credit) per person, and student loan interest for the return. */
@Component({
  selector: 'app-savings-step',
  imports: [ReactiveFormsModule, StepActions, YesNo],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>Savings and school loans</h2>
      <app-yes-no
        id="iraq"
        question="Did you put money in an IRA?"
        help="An IRA is a savings account for retirement. Not your job plan."
        [value]="ira()"
        (answer)="ira.set($event)"
      />
      @if (ira()) {
        <form [formGroup]="form">
          @for (person of people(); track person.role) {
            <div class="person" [formGroup]="person.form">
              <h3>{{ person.name }}</h3>
              <div class="field">
                <label [for]="person.role + 'trad'">Traditional IRA: how much did you put in?</label>
                <input [id]="person.role + 'trad'" type="number" inputmode="numeric" min="0" step="1" formControlName="traditional" />
                <span class="hint">Put 0 if none.</span>
              </div>
              <div class="field">
                <label [for]="person.role + 'roth'">Roth IRA: how much did you put in?</label>
                <input [id]="person.role + 'roth'" type="number" inputmode="numeric" min="0" step="1" formControlName="roth" />
                <span class="hint">Put 0 if none.</span>
              </div>
              <div class="field">
                <label [for]="person.role + 'dist'">Did you take money out of a retirement account?</label>
                <input [id]="person.role + 'dist'" type="number" inputmode="numeric" min="0" step="1" formControlName="distributions" />
                <span class="hint">Add up the last 3 years. Put 0 if none.</span>
              </div>
            </div>
          }
        </form>
      }
      <app-yes-no
        id="loanq"
        question="Did you pay interest on a student loan?"
        help="Look for Form 1098-E."
        [value]="hasLoan()"
        (answer)="hasLoan.set($event)"
      />
      @if (hasLoan()) {
        <form [formGroup]="form">
          <div class="field">
            <label for="loan">Interest you paid in {{ store.taxReturn()?.taxYear }}</label>
            <input id="loan" type="number" inputmode="numeric" min="0" step="1" formControlName="loan" />
          </div>
        </form>
      }
      @for (warning of warnings(); track warning) {
        <div class="banner">{{ warning }}</div>
      }
      <app-step-actions [back]="['../hsa']" [disabled]="form.invalid || anyInvalid() || store.saving()" (next)="next()" />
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

  protected readonly ira = signal<boolean | null>(
    this.people().some((p) => Object.values(p.form.getRawValue()).some((v) => v > 0)) ? true : null,
  );
  protected readonly hasLoan = signal<boolean | null>(
    (this.store.taxReturn()?.studentLoanInterest ?? 0) > 0 ? true : null,
  );

  protected anyInvalid(): boolean {
    return this.ira() === null || this.hasLoan() === null || this.people().some((p) => p.form.invalid);
  }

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
    const none = { traditional: 0, roth: 0, distributions: 0 };
    for (const p of this.people()) byRole[p.role] = this.ira() ? p.form.getRawValue() : none;
    if (await this.store.saveSavings(byRole, this.hasLoan() ? this.form.controls.loan.value : 0))
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'credits']);
  }
}
