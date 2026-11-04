import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { EligibilityAnswers, GateStop } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';

interface Check {
  key: keyof EligibilityAnswers;
  label: string;
}

const groups: { title: string; checks: Check[] }[] = [
  {
    title: 'Income',
    checks: [
      {
        key: 'hasOtherIncome',
        label:
          'I had other income: interest, dividends, unemployment, Social Security, retirement withdrawals, 1099-NEC or 1099-K, rental, crypto or gambling.',
      },
      {
        key: 'hasMultipleW2PerPerson',
        label: 'One person on this return had more than one W-2 from different employers.',
      },
    ],
  },
  {
    title: 'Household situations',
    checks: [
      {
        key: 'canBeClaimedAsDependent',
        label: 'Someone else can claim me (or my spouse) as a dependent.',
      },
      {
        key: 'isMarriedFilingSeparatelyOrSurvivingSpouse',
        label: 'I am married and filing separately, or I am a qualifying surviving spouse.',
      },
      {
        key: 'isNotResidentAllYear',
        label: 'I was not a U.S. citizen or resident for the whole year.',
      },
      {
        key: 'hasMarketplaceInsurance',
        label: 'I had health insurance through the Marketplace (Form 1095-A).',
      },
    ],
  },
  {
    title: 'Deductions and credits',
    checks: [
      {
        key: 'hasAdjustmentsToIncome',
        label: 'I want to claim an HSA, IRA, student loan interest or educator expense adjustment.',
      },
      { key: 'hasDependentCareCosts', label: 'I paid child or dependent care costs.' },
      { key: 'hasEducationCredit', label: 'I want to claim an education credit.' },
      { key: 'isItemizing', label: 'I want to itemize deductions.' },
      {
        key: 'hasNewVehicleLoanInterest',
        label: 'I paid interest on a new-vehicle loan I want to deduct.',
      },
      {
        key: 'hasEstimatedPaymentsOrAppliedRefund',
        label: 'I made estimated tax payments or applied last year’s refund to this year.',
      },
    ],
  },
];

@Component({
  selector: 'app-fit-step',
  imports: [ReactiveFormsModule, StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>Check fit</h2>
      <p>
        This wizard handles simple returns with only W-2 income. Check anything that applies to you.
      </p>
      <form [formGroup]="form">
        @for (group of groups; track group.title) {
          <fieldset class="field">
            <legend class="label">{{ group.title }}</legend>
            <ul class="checks">
              @for (check of group.checks; track check.key) {
                <li>
                  <label
                    ><input type="checkbox" role="switch" [formControlName]="check.key" />
                    {{ check.label }}</label
                  >
                </li>
              }
            </ul>
          </fieldset>
        }
      </form>

      @if (stops().length > 0) {
        <div class="banner" role="alert">
          <strong>This wizard cannot file your return.</strong>
          <ul>
            @for (stop of stops(); track stop.reason) {
              <li>{{ stop.title }}: you need {{ stop.formsNeeded }}.</li>
            }
          </ul>
          <p>
            Try
            <a
              href="https://www.irs.gov/filing/free-file-do-your-federal-taxes-for-free"
              target="_blank"
              rel="noopener"
              >IRS Free File</a
            >
            or find free help from
            <a href="https://www.irs.gov/vita" target="_blank" rel="noopener">VITA</a>.
          </p>
        </div>
      }
      <app-step-actions
        [label]="noneApply() ? 'None of these apply: continue' : 'Check my answers'"
        [disabled]="store.saving()"
        (next)="next()"
      />
    </section>
  `,
})
export class FitStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  protected readonly groups = groups;
  protected readonly stops = signal<GateStop[]>([]);

  protected readonly form = inject(FormBuilder).nonNullable.group(
    Object.fromEntries(groups.flatMap((g) => g.checks).map((c) => [c.key, false])) as Record<
      keyof EligibilityAnswers,
      boolean
    >,
  );

  constructor() {
    const saved = this.store.taxReturn()?.eligibility;
    if (saved) this.form.patchValue(saved);
  }

  protected noneApply(): boolean {
    return Object.values(this.form.getRawValue()).every((v) => !v);
  }

  protected async next(): Promise<void> {
    const eligible = await this.store.saveEligibility(
      this.form.getRawValue() as EligibilityAnswers,
    );
    this.stops.set(this.store.eligibility()?.stops ?? []);
    if (eligible)
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'household']);
  }
}
