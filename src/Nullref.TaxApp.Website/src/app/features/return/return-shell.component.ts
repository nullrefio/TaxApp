import { ChangeDetectionStrategy, Component, computed, effect, inject } from '@angular/core';
import { ApiProblem } from '@core/api/api.types';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { WizardStep, stepTitles, wizardSteps } from '@app/store/wizard-steps';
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
    h1 {
      font-size: 1.3rem;
    }
    .estimate {
      display: flex;
      align-items: baseline;
      gap: 8px;
      flex-wrap: wrap;
      margin: 0 0 12px;
      padding: 12px 16px;
      border: 1px solid var(--color-border);
      border-radius: var(--radius);
      background: var(--color-surface-alt);
    }
    .estimate strong {
      font-size: 1.8rem;
      color: var(--color-accent);
    }
    .estimate.owed strong {
      color: var(--color-text);
    }
    .estimate small {
      flex-basis: 100%;
      color: var(--color-text-muted);
    }
    .progress {
      margin: 0 0 4px;
      font-weight: 600;
    }
    .bar {
      height: 8px;
      margin: 0 0 12px;
      border-radius: 999px;
      background: var(--color-border);
      overflow: hidden;
    }
    .bar div {
      height: 100%;
      background: var(--color-primary);
    }
    details {
      margin: 0 0 var(--space);
    }
    summary {
      cursor: pointer;
      color: var(--color-text-muted);
      margin-bottom: 8px;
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
        </div>
        @if (store.estimate(); as estimate) {
          <div class="estimate" [class.owed]="estimate.kind === 'owed'" aria-live="polite">
            <span>{{ estimate.kind === 'refund' ? "You'll get back about" : "You'll owe about" }}</span>
            <strong>{{ money(estimate.amount) }}</strong>
            <small>This changes as you add your information.</small>
          </div>
        }
        @if (stepNumber() > 0) {
          <p class="progress">Step {{ stepNumber() }} of {{ steps.length }} · {{ titles[currentStep()] }}</p>
          <div class="bar" aria-hidden="true"><div [style.width.%]="(stepNumber() / steps.length) * 100"></div></div>
        }
        <details>
          <summary>All steps</summary>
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
        </details>
        @if (store.problem(); as problem) {
          @for (message of messagesOf(problem); track $index) {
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

  /** The API's title alone ("One or more validation errors occurred") does not say what to fix. */
  protected messagesOf(problem: ApiProblem): string[] {
    return [...problem.messages, ...Object.values(problem.fields ?? {}).flat()];
  }

  constructor() {
    // A button that seems to do nothing is a stall: the message is at the top of the page.
    effect(() => {
      if (this.store.problem()) window.scrollTo?.({ top: 0 });
    });
  }

  private readonly router = inject(Router);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      map(() => this.router.url),
      startWith(this.router.url),
    ),
    { initialValue: this.router.url },
  );
  /** The step in the address, such as /return/<id>/w2. */
  protected readonly currentStep = computed(() => this.url().split('?')[0].split('/')[3] as WizardStep);
  protected readonly stepNumber = computed(() => wizardSteps.indexOf(this.currentStep()) + 1);
}
