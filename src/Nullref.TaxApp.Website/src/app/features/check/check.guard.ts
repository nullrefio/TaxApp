import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { resolveScreen } from '@core/quiz/quiz-flow';
import { QuizSession } from '@core/quiz/quiz-session.service';

/** Keeps people on a page that is true for their answers: no skipping ahead, and stop and done only when they apply. */
export const checkGuard: CanActivateFn = (route) => {
  const session = inject(QuizSession);
  const router = inject(Router);
  const wanted = route.paramMap.get('screen') ?? '';
  const target = resolveScreen(session.answers(), wanted);
  return target === wanted ? true : router.createUrlTree(['/check', target]);
};
