import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { WizardStep, wizardSteps } from '@app/store/wizard-steps';

/** Opening a return goes to where the filer left off, not back to the first question. */
export const resumeGuard: CanActivateFn = async (route) => {
  const store = inject(ReturnDraftStore);
  const router = inject(Router);
  const taxReturnId = route.paramMap.get('taxReturnId') ?? route.parent!.paramMap.get('taxReturnId')!;

  try {
    await store.load(taxReturnId);
  } catch {
    return router.createUrlTree(['/returns']);
  }

  const step = store.taxReturn()?.isFitConfirmed ? store.firstUnfinished() : 'fit';
  return router.createUrlTree(['/return', taxReturnId, step]);
};

/** Opens a step only when the earlier ones are done; otherwise sends the filer to the first unfinished step. */
export const stepGuard: CanActivateFn = async (route) => {
  const store = inject(ReturnDraftStore);
  const router = inject(Router);
  const taxReturnId = route.paramMap.get('taxReturnId')!;
  const step = route.data['step'] as WizardStep;

  try {
    if (store.taxReturn()?.taxReturnId !== taxReturnId) await store.load(taxReturnId);
  } catch {
    return router.createUrlTree(['/returns']);
  }

  if (!wizardSteps.includes(step) || store.isOpen(step)) return true;
  return router.createUrlTree(['/return', taxReturnId, store.firstUnfinished()]);
};
