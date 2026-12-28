import { EligibilityAnswers } from '@core/api/api.types';
import {
  fitQuestions,
  noAnswers,
} from '@app/features/return/steps/fit-questions';

/** What is said when an answer means we cannot do the return. Plain words, no blame. */
export interface QuizStop {
  title: string;
  why: string;
}

interface ScreenBase {
  id: string;
  title: string;
  help: string;
}

export interface YesNoScreen extends ScreenBase {
  kind: 'yesno';
  /** The button that ends the quiz with a stop. */
  stopOn: 'yes' | 'no';
  stop: QuizStop;
  /** The eligibility answer this question feeds, when it feeds one. */
  fitKey?: keyof EligibilityAnswers;
  /** True when "Yes" means the situation does NOT apply. */
  invert?: boolean;
}

export interface ChoiceScreen extends ScreenBase {
  kind: 'choice';
  options: { value: number; label: string }[];
}

export type QuizScreen = YesNoScreen | ChoiceScreen;

/** Answers by screen id: Yes/No as booleans, the number of jobs as a number. */
export type QuizAnswers = Readonly<Record<string, boolean | number>>;

const fitStops: Record<string, QuizStop> = {
  isItemizing: {
    title: 'You want to list your deductions one by one',
    why: 'We only use the standard deduction, which is right for most people.',
  },
  isMarriedFilingSeparatelyOrSurvivingSpouse: {
    title: 'You are married and want your own return, or your spouse died in the last 2 years',
    why: 'That kind of return uses different rules. We cannot do it yet.',
  },
  isNotResidentAllYear: {
    title: 'You were not a U.S. citizen or resident all year',
    why: 'That needs a different IRS form. We cannot do it yet.',
  },
  hasMarketplaceInsurance: {
    title: 'You bought health insurance through the Marketplace',
    why: 'Form 1095-A needs extra forms that we do not do yet.',
  },
  hasAdjustmentsToIncome: {
    title: 'You paid alimony, moving costs or health insurance for your own business',
    why: 'That needs extra forms that we do not do yet.',
  },
  hasNewVehicleLoanInterest: {
    title: 'You want to deduct interest on a new vehicle loan',
    why: 'That needs an extra form that we do not do yet.',
  },
  hasForeignAccountOrTrust: {
    title: 'You have a bank account in another country, or a foreign trust',
    why: 'That needs extra forms that we do not do yet.',
  },
};

const fitScreens: YesNoScreen[] = fitQuestions
  .filter((q) => q.key !== 'hasOtherIncome')
  .map((q) => ({
    kind: 'yesno',
    id: q.key,
    title: q.title,
    help: q.help,
    stopOn: q.invert ? 'no' : 'yes',
    stop: fitStops[q.key],
    fitKey: q.key,
    invert: q.invert,
  }));

/** One question per page, in this order. The easy ones come first; the "we cannot do that" ones come before the account. */
export const quizScreens: QuizScreen[] = [
  {
    kind: 'yesno',
    id: 'hasW2',
    title: 'Did you get a W-2 from a job for 2025?',
    help: 'A W-2 is a form your employer gives you in January or February. It shows what you were paid.',
    stopOn: 'no',
    stop: {
      title: 'You do not have a W-2',
      why: 'We make returns for people who were paid by an employer and got a W-2.',
    },
  },
  {
    kind: 'choice',
    id: 'jobs',
    title: 'How many W-2s did you get?',
    help: 'You get one from each job. More than one is fine. We can do them all.',
    options: [
      { value: 1, label: '1' },
      { value: 2, label: '2' },
      { value: 3, label: '3' },
      { value: 4, label: '4 or more' },
    ],
  },
  {
    kind: 'yesno',
    id: 'selfEmployed',
    title: 'Did you work for yourself in 2025?',
    help: 'Gig work like Uber or DoorDash, a side business, or selling things. You got a 1099 form, not a W-2.',
    stopOn: 'yes',
    fitKey: 'hasOtherIncome',
    stop: {
      title: 'You worked for yourself',
      why: 'Self-employed taxes need extra forms that we do not do yet.',
    },
  },
  {
    kind: 'yesno',
    id: 'rental',
    title: 'Did you get rent from a house or apartment you own?',
    help: 'Answer No if you only pay rent yourself.',
    stopOn: 'yes',
    fitKey: 'hasOtherIncome',
    stop: {
      title: 'You get rent money',
      why: 'Rental income needs extra forms that we do not do yet.',
    },
  },
  {
    kind: 'yesno',
    id: 'invest',
    title: 'Did you sell stocks or crypto, or win money gambling?',
    help: 'Bank interest, Social Security, a pension and unemployment are fine. Answer No for those.',
    stopOn: 'yes',
    fitKey: 'hasOtherIncome',
    stop: {
      title: 'You sold stocks or crypto, or won gambling money',
      why: 'That needs extra forms that we do not do yet.',
    },
  },
  ...fitScreens,
  {
    kind: 'yesno',
    id: 'printOk',
    title: 'Are you OK printing your return and mailing it?',
    help: 'We do not send it to the IRS for you. You print it, sign it and mail it.',
    stopOn: 'no',
    stop: {
      title: 'You want to file online',
      why: 'We only make a return you print and mail.',
    },
  },
];

const ids = quizScreens.map((s) => s.id);
export const firstScreenId = ids[0];

export function screenById(id: string): QuizScreen | undefined {
  return quizScreens.find((s) => s.id === id);
}

export function indexOfScreen(id: string): number {
  return ids.indexOf(id);
}

/** The id after this one, or 'done' after the last question. */
export function nextScreenId(id: string): string {
  const index = ids.indexOf(id);
  return index >= 0 && index < ids.length - 1 ? ids[index + 1] : 'done';
}

export function previousScreenId(id: string): string | null {
  const index = ids.indexOf(id);
  return index > 0 ? ids[index - 1] : null;
}

function stopFor(screen: QuizScreen, answers: QuizAnswers): QuizStop | null {
  if (screen.kind !== 'yesno') return null;
  const value = answers[screen.id];
  if (typeof value !== 'boolean') return null;
  return (value ? 'yes' : 'no') === screen.stopOn ? screen.stop : null;
}

/** The first question whose answer means we cannot do this return. */
export function firstStop(answers: QuizAnswers): { screen: QuizScreen; stop: QuizStop } | null {
  for (const screen of quizScreens) {
    const stop = stopFor(screen, answers);
    if (stop) return { screen, stop };
  }
  return null;
}

export function firstUnanswered(answers: QuizAnswers): QuizScreen | null {
  return quizScreens.find((s) => answers[s.id] === undefined) ?? null;
}

/** All questions answered and none of them a stop. */
export function isComplete(answers: QuizAnswers): boolean {
  return firstStop(answers) === null && firstUnanswered(answers) === null;
}

/**
 * Which page to show for the page asked for. People can go back to any question they already reached, but cannot skip
 * ahead, and the stop and done pages only show when they are true.
 */
export function resolveScreen(answers: QuizAnswers, requested: string): string {
  const stop = firstStop(answers);
  const open = firstUnanswered(answers);
  if (stop) {
    if (requested === 'stop') return 'stop';
    const index = ids.indexOf(requested);
    return index >= 0 && index <= ids.indexOf(stop.screen.id) ? requested : 'stop';
  }
  if (requested === 'stop') return open?.id ?? 'done';
  if (!open) return requested === 'done' || ids.includes(requested) ? requested : 'done';
  const index = ids.indexOf(requested);
  return index >= 0 && index <= ids.indexOf(open.id) ? requested : open.id;
}

/** How many W-2s the person said they got (4 means 4 or more), or null when not answered. */
export function jobCount(answers: QuizAnswers): number | null {
  const value = answers['jobs'];
  return typeof value === 'number' ? value : null;
}

/** The answers the API wants, built from what was said before there was an account. */
export function eligibilityFromAnswers(answers: QuizAnswers): EligibilityAnswers {
  const result: EligibilityAnswers = { ...noAnswers };
  for (const screen of quizScreens) {
    const value = answers[screen.id];
    if (screen.kind !== 'yesno' || !screen.fitKey || typeof value !== 'boolean') continue;
    const stored = screen.invert ? !value : value;
    if (screen.fitKey === 'hasOtherIncome') result.hasOtherIncome = result.hasOtherIncome || stored;
    else result[screen.fitKey] = stored;
  }
  return result;
}

