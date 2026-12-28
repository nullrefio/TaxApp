import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { EligibilityAnswers, GateStop } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { appliesWhen, fitQuestions, noAnswers, shownAnswer, storedAnswer } from './fit-questions';

/** Eight short yes/no questions, one per screen. A Yes that this wizard cannot file stops early and kindly. */
@Component({
  selector: 'app-fit-step',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .question {
      font-size: 1.6rem;
      margin: 0 0 8px;
    }
    .help {
      margin: 0 0 16px;
      color: var(--color-text-muted);
      font-size: 1.05rem;
    }
    .count {
      margin: 0 0 8px;
      color: var(--color-text-muted);
      font-size: 0.9rem;
    }
    .intro {
      margin: 0 0 16px;
      font-size: 1.05rem;
    }
    .choices {
      display: grid;
      gap: 12px;
      margin: 16px 0;
    }
    .choices button {
      min-height: 56px;
      font-size: 1.1rem;
    }
    .links {
      display: grid;
      gap: 8px;
      margin: 16px 0;
    }
  `,
  template: `
    <section class="card">
      @if (stops().length > 0) {
        <h2 class="question">We can't do your return here</h2>
        <p class="help">We found something we can't file yet. This is not your fault.</p>
        <ul>
          @for (stop of stops(); track stop.reason) {
            <li>{{ stop.title }}. You would need {{ stop.formsNeeded }}.</li>
          }
        </ul>
        <p>These free options may work for you:</p>
        <div class="links">
          <a href="https://www.irs.gov/filing/free-file-do-your-federal-taxes-for-free" target="_blank" rel="noopener">IRS Free File</a>
          <a href="https://www.irs.gov/vita" target="_blank" rel="noopener">VITA, free help from a person</a>
        </div>
        <div class="choices">
          <button type="button" (click)="changeAnswer()">Change my answer</button>
        </div>
      } @else {
        @if (index() === 0) {
          <p class="intro">Eight quick questions to make sure we can do your return.</p>
        }
        <p class="count">Question {{ index() + 1 }} of {{ total }}</p>
        <h2 class="question">{{ question().title }}</h2>
        <p class="help">{{ question().help }}</p>
        <div class="choices">
          <button type="button" [class.primary]="selected() === false" [disabled]="store.saving()" (click)="answer(false)">No</button>
          <button type="button" [class.primary]="selected() === true" [disabled]="store.saving()" (click)="answer(true)">Yes</button>
        </div>
        @if (index() > 0) {
          <button type="button" (click)="back()">Back</button>
        }
      }
    </section>
  `,
})
export class FitStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);

  protected readonly total = fitQuestions.length;
  protected readonly index = signal(0);
  protected readonly stops = signal<GateStop[]>([]);
  private readonly answers = signal<EligibilityAnswers>({
    ...noAnswers,
    ...(this.store.taxReturn()?.eligibility ?? {}),
  });

  protected readonly question = computed(() => fitQuestions[this.index()]);
  /** What the person already answered for this question (the stored value shown the way the question asks it). */
  protected readonly selected = computed(() => {
    const q = this.question();
    if (!this.answered().has(q.key) && !this.store.eligibilityChecked()) return null;
    return shownAnswer(q, this.answers()[q.key]);
  });
  private readonly answered = signal<ReadonlySet<string>>(new Set());

  protected back(): void {
    this.index.update((i) => Math.max(0, i - 1));
  }

  protected changeAnswer(): void {
    this.stops.set([]);
  }

  protected async answer(yes: boolean): Promise<void> {
    const q = this.question();
    this.answers.update((a) => ({ ...a, [q.key]: storedAnswer(q, yes) }));
    this.answered.update((set) => new Set(set).add(q.key));
    const last = this.index() === fitQuestions.length - 1;
    if (!appliesWhen(q, yes) && !last) {
      this.index.update((i) => i + 1);
      return;
    }
    const eligible = await this.store.saveEligibility(this.answers());
    this.stops.set(this.store.eligibility()?.stops ?? []);
    if (eligible)
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'household']);
  }
}
