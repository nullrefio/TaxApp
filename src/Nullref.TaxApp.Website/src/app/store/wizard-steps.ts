import { TaxReturn } from '@core/api/api.types';

export const wizardSteps = [
  'fit',
  'household',
  'status',
  'w2',
  'extras',
  'review',
  'print',
] as const;
export type WizardStep = (typeof wizardSteps)[number];

export const stepTitles: Record<WizardStep, string> = {
  fit: 'Check fit',
  household: 'Household',
  status: 'Filing status',
  w2: 'W-2s',
  extras: 'Extras',
  review: 'Review',
  print: 'Print and mail',
};

/** What a return needs before each step makes sense. A step is open when every earlier requirement is met. */
export function firstUnfinishedStep(taxReturn: TaxReturn, eligibilityChecked: boolean): WizardStep {
  const hasHousehold = taxReturn.filingStatus !== 'Unknown' && taxReturn.filers.length > 0;
  if (!hasHousehold) return eligibilityChecked ? 'household' : 'fit';
  if (taxReturn.w2s.length === 0) return 'w2';
  return 'review';
}

/** The furthest step a filer may open now. Steps up to and including it are reachable. */
export function furthestOpenStep(taxReturn: TaxReturn, eligibilityChecked: boolean): WizardStep {
  const hasHousehold = taxReturn.filingStatus !== 'Unknown' && taxReturn.filers.length > 0;
  if (!hasHousehold) return eligibilityChecked ? 'household' : 'fit';
  if (taxReturn.w2s.length === 0) return 'w2';
  return 'print';
}

export function isStepOpen(
  step: WizardStep,
  taxReturn: TaxReturn,
  eligibilityChecked: boolean,
): boolean {
  return (
    wizardSteps.indexOf(step) <=
    wizardSteps.indexOf(furthestOpenStep(taxReturn, eligibilityChecked))
  );
}

export function nextStep(step: WizardStep): WizardStep | null {
  const index = wizardSteps.indexOf(step);
  return index >= 0 && index < wizardSteps.length - 1 ? wizardSteps[index + 1] : null;
}

export function previousStep(step: WizardStep): WizardStep | null {
  const index = wizardSteps.indexOf(step);
  return index > 0 ? wizardSteps[index - 1] : null;
}
