import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { Router } from '@angular/router';
import { FilingStatus } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';

const reasons: Record<FilingStatus, string> = {
  Unknown: '',
  Single: 'You are not married.',
  MarriedFilingJointly:
    'You are married. You and your spouse file one return.',
  HeadOfHousehold:
    'You are not married. You support a child or relative and pay most of the home costs.',
  QualifyingSurvivingSpouse:
    'Your spouse died in the last 2 years and your child lives with you. You get the same rates as a married couple.',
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
      <h2>You file as</h2>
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
