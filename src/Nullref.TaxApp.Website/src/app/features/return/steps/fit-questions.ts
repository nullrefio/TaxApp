import { EligibilityAnswers } from '@core/api/api.types';

export interface FitQuestion {
  key: keyof EligibilityAnswers;
  /** The question, in plain words. */
  title: string;
  /** One short line of help under the question. */
  help: string;
  /** True when "Yes" means the situation does NOT apply (the stored answer is then the opposite). */
  invert?: boolean;
}

/** One question per screen. Every "applies" answer is something this wizard cannot file, so it stops early. */
export const fitQuestions: FitQuestion[] = [
  {
    key: 'hasOtherIncome',
    title: 'Did you earn money outside a W-2 job?',
    help: 'Examples: a side job on a 1099, rent, selling stocks or crypto, gambling wins. Bank interest, Social Security, a pension and unemployment are fine: say No.',
  },
  {
    key: 'isItemizing',
    title: 'Do you want to list your deductions one by one?',
    help: 'This is called itemizing. Most people take the standard deduction instead. If you are not sure, answer No.',
  },
  {
    key: 'isMarriedFilingSeparatelyOrSurvivingSpouse',
    title: 'Are you married and filing apart from your spouse?',
    help: 'Answer Yes if you are married and want your own return, or if your spouse died in the last 2 years and you have a child at home.',
  },
  {
    key: 'isNotResidentAllYear',
    title: 'Were you a U.S. citizen or resident for all of 2025?',
    help: 'Answer No if you lived in another country for part of the year, or you were not a citizen or resident for the whole year.',
    invert: true,
  },
  {
    key: 'hasMarketplaceInsurance',
    title: 'Did you buy health insurance through the Marketplace (HealthCare.gov)?',
    help: 'If you did, you got a Form 1095-A in the mail. Insurance from your job does not count.',
  },
  {
    key: 'hasAdjustmentsToIncome',
    title: 'Did you pay alimony, moving costs, or health insurance for your own business?',
    help: 'Most people did not. Answer No if you are not sure.',
  },
  {
    key: 'hasNewVehicleLoanInterest',
    title: 'Did you pay interest on a loan for a new car or truck you bought after 2024, and want to deduct it?',
    help: 'Answer No if you did not buy a new vehicle with a loan.',
  },
  {
    key: 'hasForeignAccountOrTrust',
    title: 'Do you have a bank account in another country, or a foreign trust?',
    help: 'Most people do not.',
  },
];

/** The answer a person gave (Yes or No on screen) for a stored value. */
export function shownAnswer(question: FitQuestion, stored: boolean): boolean {
  return question.invert ? !stored : stored;
}

/** The value to store when the person presses Yes or No on screen. */
export function storedAnswer(question: FitQuestion, yes: boolean): boolean {
  return question.invert ? !yes : yes;
}

/** True when pressing this button means "this situation applies" (the wizard will stop). */
export function appliesWhen(question: FitQuestion, yes: boolean): boolean {
  return storedAnswer(question, yes);
}

/** Nothing applies. The starting point for any set of answers. */
export const noAnswers: EligibilityAnswers = {
  hasOtherIncome: false,
  hasMultipleW2PerPerson: false,
  canBeClaimedAsDependent: false,
  isMarriedFilingSeparatelyOrSurvivingSpouse: false,
  isNotResidentAllYear: false,
  hasMarketplaceInsurance: false,
  hasAdjustmentsToIncome: false,
  hasDependentCareCosts: false,
  hasEducationCredit: false,
  isItemizing: false,
  hasNewVehicleLoanInterest: false,
  hasEstimatedPaymentsOrAppliedRefund: false,
  hasForeignAccountOrTrust: false,
};
