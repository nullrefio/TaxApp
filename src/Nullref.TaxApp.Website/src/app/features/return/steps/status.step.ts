import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { FilingStatus } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';

const reasons: Record<FilingStatus, string> = {
  Unknown: '',
  Single: 'You are unmarried and have no dependent you pay more than half the cost of a home for.',
  MarriedFilingJointly:
    'You were married on December 31 and are filing one return with your spouse.',
  HeadOfHousehold:
    'You are unmarried, have a dependent, and paid more than half the cost of keeping up your home.',
  QualifyingSurvivingSpouse:
    'Your spouse died in one of the last two years and you have a dependent child living with you. You use the joint tax rates and standard deduction.',
};

const names: Record<FilingStatus, string> = {
  Unknown: '',
  Single: 'Single',
  MarriedFilingJointly: 'Married filing jointly',
  HeadOfHousehold: 'Head of household',
  QualifyingSurvivingSpouse: 'Qualifying surviving spouse',
};

@Component({
  selector: 'app-status-step',
  imports: [StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>Your filing status</h2>
      <p>
        <strong>{{ name() }}</strong>
      </p>
      <p>{{ reason() }}</p>
      <p class="muted">
        Not what you expected? Go back and change your answers, or use the IRS tool
        <a
          href="https://www.irs.gov/help/ita/what-is-my-filing-status"
          target="_blank"
          rel="noopener"
          >What is my filing status?</a
        >
      </p>
      <app-step-actions [back]="['../household']" (next)="next()" />
    </section>
  `,
})
export class StatusStep {
  private readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  protected readonly name = computed(
    () => names[this.store.taxReturn()?.filingStatus ?? 'Unknown'],
  );
  protected readonly reason = computed(
    () => reasons[this.store.taxReturn()?.filingStatus ?? 'Unknown'],
  );

  protected next(): void {
    void this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'w2']);
  }
}
