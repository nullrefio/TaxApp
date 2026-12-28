import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { map } from 'rxjs';
import {
  QuizScreen,
  firstStop,
  indexOfScreen,
  jobCount,
  nextScreenId,
  previousScreenId,
  quizScreens,
  screenById,
} from '@core/quiz/quiz-flow';
import { BrowserSession } from '@core/browser-session/browser-session.service';
import { QuizSession } from '@core/quiz/quiz-session.service';

/**
 * "Can we do your taxes?" One question on each page, before there is any account. A page for a question, one for
 * "we cannot do it" and one for "good news, make an account". Each page has its own address so Back works.
 */
@Component({
  selector: 'app-check-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .wrap {
      max-width: 640px;
      margin: 0 auto;
      padding: 24px 16px 0;
    }
    .progress {
      height: 10px;
      border-radius: 999px;
      background: var(--color-surface-alt);
      overflow: hidden;
      margin-bottom: 32px;
    }
    .progress span {
      display: block;
      height: 100%;
      background: var(--color-primary);
      transition: width 0.2s;
    }
    h1 {
      font-size: clamp(1.8rem, 6vw, 2.4rem);
      line-height: 1.2;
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
      margin: 0 0 24px;
    }
    .choices.two {
      grid-template-columns: 1fr 1fr;
    }
    .choices button,
    .choices .btn,
    .big {
      min-height: 64px;
      font-size: 1.25rem;
      border-radius: 14px;
    }
    .links {
      display: grid;
      gap: 8px;
      margin: 0 0 24px;
    }
    .back {
      display: inline-block;
      margin-top: 8px;
    }
    .reason {
      font-weight: 700;
    }
  `,
  template: `
    <main class="wrap">
      @switch (view()) {
        @case ('question') {
          @if (screen(); as q) {
            <div class="progress" aria-hidden="true"><span [style.width.%]="percent()"></span></div>
            <h1>{{ q.title }}</h1>
            <p class="help">{{ q.help }}</p>
            @if (q.kind === 'yesno') {
              <div class="choices two" role="group" [attr.aria-label]="q.title">
                <button type="button" [class.primary]="value() === false" (click)="answer(false)">
                  No
                </button>
                <button type="button" [class.primary]="value() === true" (click)="answer(true)">
                  Yes
                </button>
              </div>
            } @else {
              <div class="choices" role="group" [attr.aria-label]="q.title">
                @for (option of q.options; track option.value) {
                  <button
                    type="button"
                    [class.primary]="value() === option.value"
                    (click)="answer(option.value)"
                  >
                    {{ option.label }}
                  </button>
                }
              </div>
            }
            <a class="back" [routerLink]="backLink()">Back</a>
          }
        }
        @case ('stop') {
          @if (stop(); as s) {
            <div class="progress" aria-hidden="true"><span [style.width.%]="percent()"></span></div>
            <h1>We can't do your return yet</h1>
            <p class="help">This is not your fault. Thank you for telling us.</p>
            <p class="reason">{{ s.stop.title }}.</p>
            <p>{{ s.stop.why }}</p>
            <p>These free options may work for you:</p>
            <div class="links">
              <a
                href="https://www.irs.gov/filing/free-file-do-your-federal-taxes-for-free"
                target="_blank"
                rel="noopener"
                >IRS Free File</a
              >
              <a href="https://www.irs.gov/vita" target="_blank" rel="noopener"
                >VITA: free help from a person</a
              >
            </div>
            <div class="choices">
              <a class="btn big" [routerLink]="['/check', s.screen.id]"
                >I made a mistake. Change my answer</a
              >
            </div>
            <a class="back" routerLink="/">Back to the home page</a>
          }
        }
        @case ('done') {
          <div class="progress" aria-hidden="true"><span style="width: 100%"></span></div>
          <h1>Good news. We can do your return.</h1>
          <p class="help">
            Next, make a free account. It saves your answers, so you can stop and come back any
            time.
          </p>
          <div class="choices">
            <button type="button" class="primary big" [disabled]="opening()" (click)="addW2()">
              {{ opening() ? 'One moment…' : 'Add my W-2 now' }}
            </button>
            <a routerLink="/sign-up" class="btn big">Make my free account first</a>
          </div>
          <p>
            Have your W-2 ready. We read it for you and you check it. We never keep your Social
            Security number.
          </p>
          <p><a routerLink="/sign-in">I already have an account</a></p>
          <p><button type="button" (click)="startOver()">Start the questions again</button></p>
        }
      }
    </main>
  `,
})
export class CheckPage {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly session = inject(QuizSession);
  private readonly browserSession = inject(BrowserSession);

  private readonly id = toSignal(this.route.paramMap.pipe(map((p) => p.get('screen') ?? '')), {
    initialValue: '',
  });

  protected readonly screen = computed<QuizScreen | undefined>(() => screenById(this.id()));
  protected readonly stop = computed(() => firstStop(this.session.answers()));
  protected readonly view = computed(() =>
    this.id() === 'done' ? 'done' : this.id() === 'stop' ? 'stop' : 'question',
  );
  protected readonly value = computed(() => this.session.answers()[this.id()]);
  protected readonly percent = computed(() => {
    if (this.view() === 'done') return 100;
    const id = this.view() === 'stop' ? (this.stop()?.screen.id ?? '') : this.id();
    return Math.round(((indexOfScreen(id) + 1) / (quizScreens.length + 1)) * 100);
  });

  protected readonly opening = signal(false);

  protected backLink(): string[] {
    const previous = previousScreenId(this.id());
    return previous ? ['/check', previous] : ['/'];
  }

  protected answer(value: boolean | number): void {
    const id = this.id();
    this.session.set(id, value);
    const stop = firstStop(this.session.answers());
    void this.router.navigate(['/check', stop ? 'stop' : nextScreenId(id)]);
  }

  /** Saves the answers on our server for this browser (best-effort), then goes to the W-2 step. */
  protected async addW2(): Promise<void> {
    this.opening.set(true);
    const answers = this.session.answers();
    const yesNo: Record<string, boolean> = {};
    for (const [key, value] of Object.entries(answers))
      if (typeof value === 'boolean') yesNo[key] = value;
    await this.browserSession.saveAnswers(yesNo, jobCount(answers));
    await this.router.navigate(['/check/w2']);
  }

  protected startOver(): void {
    this.session.reset();
    void this.router.navigate(['/check', quizScreens[0].id]);
  }
}
