import { TaxReturn } from '@core/api/api.types';

export const wizardSteps = [
  'fit',
  'household',
  'status',
  'w2',
  'income',
  'hsa',
  'savings',
  'credits',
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
  income: 'Other income',
  hsa: 'HSA',
  savings: 'IRA and student loans',
  credits: 'Education and child care',
  extras: 'Extras',
  review: 'Review',
  print: 'Print and mail',
};

/** A return has something to calculate once it holds a W-2 or another income document. */
export function hasIncome(taxReturn: TaxReturn): boolean {
  return taxReturn.w2s.length > 0 || taxReturn.incomeDocuments.length > 0;
}

/** True when a W-2 shows employer HSA money (box 12 code W) for a person who has no HSA details yet. */
export function needsHsaDetails(taxReturn: TaxReturn): boolean {
  return taxReturn.w2s.some(
    (w) =>
      w.box12Entries.some((e) => e.code === 'W') &&
      !taxReturn.filers.find((f) => f.role === w.filerRole)?.hsa,
  );
}

/** What a return needs before each step makes sense. A step is open when every earlier requirement is met. */
export function firstUnfinishedStep(taxReturn: TaxReturn, eligibilityChecked: boolean): WizardStep {
  const hasHousehold = taxReturn.filingStatus !== 'Unknown' && taxReturn.filers.length > 0;
  if (!hasHousehold) return eligibilityChecked ? 'household' : 'fit';
  if (!hasIncome(taxReturn)) return 'w2';
  if (needsHsaDetails(taxReturn)) return 'hsa';
  return 'review';
}

/** The furthest step a filer may open now. Steps up to and including it are reachable. */
export function furthestOpenStep(taxReturn: TaxReturn, eligibilityChecked: boolean): WizardStep {
  const hasHousehold = taxReturn.filingStatus !== 'Unknown' && taxReturn.filers.length > 0;
  if (!hasHousehold) return eligibilityChecked ? 'household' : 'fit';
  if (!hasIncome(taxReturn)) return 'income';
  if (needsHsaDetails(taxReturn)) return 'hsa';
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
