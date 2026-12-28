import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { ApiProblem } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { BrowserSession } from '@core/browser-session/browser-session.service';
import { QuizSession } from '@core/quiz/quiz-session.service';
import { QuizClaim } from '@app/store/quiz-claim.service';

const currentTaxYear = 2025;

/** Right after sign-up: the answers from before the account are saved, and the person picks how to add the W-2. */
@Component({
  selector: 'app-start-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .wrap {
      max-width: 640px;
      margin: 0 auto;
      padding: 32px 16px 0;
    }
    h1 {
      font-size: clamp(1.8rem, 6vw, 2.4rem);
      margin: 0 0 12px;
    }
    .help {
      font-size: 1.1rem;
      color: var(--color-text-muted);
      margin: 0 0 24px;
    }
    .choices {
      display: grid;
      gap: 12px;
    }
    .choices .btn,
    .choices button {
      min-height: 64px;
      font-size: 1.25rem;
      border-radius: 14px;
    }
  `,
  template: `
    <main class="wrap">
      <h1>Add your W-2</h1>
      <p class="help">Your answers are saved. How do you want to add your W-2?</p>
      @if (error()) {
        <div class="banner error" role="alert">{{ error() }}</div>
      }
      @if (ready()) {
        <div class="choices">
          @if (keptW2() > 0) {
            <a routerLink="/import" class="btn primary">
              Use the {{ keptW2() === 1 ? 'W-2' : keptW2() + ' W-2s' }} I already checked
            </a>
          }
          <a routerLink="/import" class="btn" [class.primary]="keptW2() === 0"
            >Upload my W-2 (PDF)</a
          >
          <button type="button" (click)="typeIt()" [disabled]="busy()">I will type it in</button>
        </div>
      }
    </main>
  `,
})
export class StartPage implements OnInit {
  private readonly api = inject(TaxApiService);
  private readonly router = inject(Router);
  private readonly quiz = inject(QuizSession);
  private readonly claim = inject(QuizClaim);
  private readonly browserSession = inject(BrowserSession);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly ready = signal(false);
  protected readonly keptW2 = signal(0);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  async ngOnInit(): Promise<void> {
    // W-2s checked before the account move over to it here. Nothing else is needed from the old session.
    await this.browserSession.claim();
    this.keptW2.set(this.browserSession.handoff().length);

    if (!this.quiz.isComplete()) {
      void this.router.navigate(['/returns']);
      return;
    }
    this.api
      .getTaxReturns()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          // A return for this year already exists: the old answers are not needed, and a second one cannot be made.
          if (list.items.some((r) => r.taxYear === currentTaxYear)) {
            this.quiz.reset();
            void this.router.navigate(['/returns']);
          } else this.ready.set(true);
        },
        error: (problem: ApiProblem) => this.error.set(problem.messages[0]),
      });
  }

  protected typeIt(): void {
    this.busy.set(true);
    this.api
      .createTaxReturn(currentTaxYear)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: async (created) => {
          const answered = await this.claim.applyTo(created.taxReturnId);
          await this.router.navigate([
            '/return',
            created.taxReturnId,
            answered ? 'household' : 'fit',
          ]);
        },
        error: (problem: ApiProblem) => {
          this.busy.set(false);
          this.error.set(problem.messages[0]);
        },
      });
  }
}
