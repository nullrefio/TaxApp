import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { stepTitles, wizardSteps } from '@app/store/wizard-steps';
import { formatDollars } from '@shared/utilities/money';
import { StatusChip } from '@shared/components/status-chip.component';

/** The frame around every wizard step: status, the running estimate, the step list and any save error. */
@Component({
  selector: 'app-return-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, StatusChip],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .head {
      display: flex;
      gap: 16px;
      align-items: center;
      flex-wrap: wrap;
      justify-content: space-between;
    }
    .estimate {
      font-size: 1.1rem;
      font-weight: 600;
    }
    ol {
      list-style: none;
      display: flex;
      gap: 8px;
      flex-wrap: wrap;
      padding: 0;
      margin: 0 0 var(--space);
    }
    li a,
    li span {
      display: block;
      padding: 6px 12px;
      border-radius: 999px;
      border: 1px solid var(--color-border);
      text-decoration: none;
      font-size: 0.9rem;
    }
    li span {
      color: var(--color-text-muted);
    }
    li a.active {
      background: var(--color-primary);
      color: var(--color-primary-contrast);
      border-color: var(--color-primary);
    }
  `,
  template: `
    <div class="page">
      @if (store.taxReturn(); as taxReturn) {
        <div class="head">
          <h1>
            {{ taxReturn.taxYear }} federal return <app-status-chip [status]="taxReturn.status" />
          </h1>
          @if (store.estimate(); as estimate) {
            <div class="estimate" aria-live="polite">
              {{ estimate.kind === 'refund' ? 'Estimated refund' : 'Estimated amount owed' }}:
              {{ money(estimate.amount) }}
            </div>
          }
        </div>
        <nav aria-label="Steps">
          <ol>
            @for (step of steps; track step; let i = $index) {
              <li>
                @if (store.isOpen(step)) {
                  <a
                    [routerLink]="['/return', taxReturn.taxReturnId, step]"
                    routerLinkActive="active"
                    >{{ i + 1 }}. {{ titles[step] }}</a
                  >
                } @else {
                  <span>{{ i + 1 }}. {{ titles[step] }}</span>
                }
              </li>
            }
          </ol>
        </nav>
        @if (store.problem(); as problem) {
          @for (message of problem.messages; track message) {
            <div class="banner error" role="alert">{{ message }}</div>
          }
        }
        <router-outlet />
      }
    </div>
  `,
})
export class ReturnShell {
  protected readonly store = inject(ReturnDraftStore);
  protected readonly steps = wizardSteps;
  protected readonly titles = stepTitles;
  protected readonly money = formatDollars;
}
