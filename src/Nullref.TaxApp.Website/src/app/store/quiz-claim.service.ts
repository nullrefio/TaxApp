import { Injectable, inject } from '@angular/core';
import { eligibilityFromAnswers } from '@core/quiz/quiz-flow';
import { QuizSession } from '@core/quiz/quiz-session.service';
import { ReturnDraftStore } from './return-draft.store';

/** Moves the answers a person gave before they had an account into their new return, so the fit check is not asked twice. */
@Injectable({ providedIn: 'root' })
export class QuizClaim {
  private readonly quiz = inject(QuizSession);
  private readonly store = inject(ReturnDraftStore);

  /** True when the saved answers were accepted and cleared. The API still checks them, so a stop there is respected. */
  async applyTo(taxReturnId: string): Promise<boolean> {
    if (!this.quiz.isComplete()) return false;
    try {
      await this.store.load(taxReturnId);
    } catch {
      return false;
    }
    const accepted = await this.store.saveEligibility(eligibilityFromAnswers(this.quiz.answers()));
    if (accepted) this.quiz.reset();
    return accepted;
  }
}
