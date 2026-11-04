import { AbstractControl } from '@angular/forms';
import { ApiProblem } from '@core/api/api.types';

/** Puts the field errors from a 400/422 onto the matching controls; returns messages that had no control. */
export function applyProblem(
  problem: ApiProblem,
  controls: Record<string, AbstractControl>,
): string[] {
  const leftover = [...problem.messages];
  for (const [key, messages] of Object.entries(problem.fields)) {
    const name = key.split('.').pop()!;
    const control = controls[name];
    if (control) control.setErrors({ server: messages.join(' ') });
    else leftover.push(...messages);
  }
  return leftover;
}
