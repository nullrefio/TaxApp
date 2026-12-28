import {
  eligibilityFromAnswers,
  firstScreenId,
  firstStop,
  firstUnanswered,
  isComplete,
  jobCount,
  nextScreenId,
  previousScreenId,
  quizScreens,
  resolveScreen,
  QuizAnswers,
} from './quiz-flow';

/** Every question answered the way a person with a simple return would. */
function clean(): Record<string, boolean | number> {
  const answers: Record<string, boolean | number> = {};
  for (const screen of quizScreens) {
    if (screen.kind === 'choice') answers[screen.id] = 1;
    else answers[screen.id] = screen.stopOn === 'no';
  }
  return answers;
}

describe('quiz flow', () => {
  it('starts with the W-2 question, then the number of jobs', () => {
    expect(firstScreenId).toBe('hasW2');
    expect(nextScreenId('hasW2')).toBe('jobs');
    expect(previousScreenId('hasW2')).toBeNull();
    expect(previousScreenId('jobs')).toBe('hasW2');
  });

  it('ends at done and asks print-and-mail last', () => {
    const last = quizScreens[quizScreens.length - 1].id;
    expect(last).toBe('printOk');
    expect(nextScreenId(last)).toBe('done');
  });

  it('asks one thing per screen with a stop for every yes/no question', () => {
    const ids = quizScreens.map((s) => s.id);
    expect(new Set(ids).size).toBe(ids.length);
    for (const screen of quizScreens) {
      if (screen.kind === 'yesno') {
        expect(screen.stop.title.length).toBeGreaterThan(0);
        expect(screen.stop.why.length).toBeGreaterThan(0);
      }
    }
  });

  it('is complete with simple answers and has no stop', () => {
    expect(firstStop(clean())).toBeNull();
    expect(firstUnanswered(clean())).toBeNull();
    expect(isComplete(clean())).toBe(true);
  });

  it('stops when the person has no W-2', () => {
    expect(firstStop({ hasW2: false })?.stop.title).toBe('You do not have a W-2');
  });

  it('stops for self-employment, rent and stock sales', () => {
    for (const id of ['selfEmployed', 'rental', 'invest']) {
      expect(firstStop({ ...clean(), [id]: true })?.screen.id).toBe(id);
    }
  });

  it('treats "No" as the stop for the citizen-all-year and print-OK questions', () => {
    expect(firstStop({ ...clean(), isNotResidentAllYear: false })?.screen.id).toBe('isNotResidentAllYear');
    expect(firstStop({ ...clean(), printOk: false })?.screen.id).toBe('printOk');
    expect(firstStop({ ...clean(), isNotResidentAllYear: true })).toBeNull();
  });

  it('is not complete while a question is open', () => {
    const answers = { hasW2: true };
    expect(isComplete(answers)).toBe(false);
    expect(firstUnanswered(answers)?.id).toBe('jobs');
  });

  it('keeps the number of jobs', () => {
    expect(jobCount({ jobs: 3 })).toBe(3);
    expect(jobCount({})).toBeNull();
  });

  describe('resolveScreen', () => {
    it('lets a person go back to a question they already answered', () => {
      expect(resolveScreen({ hasW2: true, jobs: 2 }, 'hasW2')).toBe('hasW2');
    });

    it('does not let a person skip ahead', () => {
      expect(resolveScreen({ hasW2: true }, 'rental')).toBe('jobs');
      expect(resolveScreen({}, 'done')).toBe(firstScreenId);
    });

    it('sends an unknown page to the first open question', () => {
      expect(resolveScreen({ hasW2: true }, 'begin')).toBe('jobs');
    });

    it('shows the stop page after a stop, and the stopping question when going back', () => {
      const answers: QuizAnswers = { hasW2: true, jobs: 1, selfEmployed: true };
      expect(resolveScreen(answers, 'rental')).toBe('stop');
      expect(resolveScreen(answers, 'stop')).toBe('stop');
      expect(resolveScreen(answers, 'selfEmployed')).toBe('selfEmployed');
      expect(resolveScreen(answers, 'jobs')).toBe('jobs');
    });

    it('does not show the stop page when nothing stops', () => {
      expect(resolveScreen({ hasW2: true }, 'stop')).toBe('jobs');
      expect(resolveScreen(clean(), 'stop')).toBe('done');
    });

    it('shows done only when everything is answered', () => {
      expect(resolveScreen(clean(), 'done')).toBe('done');
      expect(resolveScreen({ hasW2: true }, 'done')).toBe('jobs');
    });
  });

  describe('eligibilityFromAnswers', () => {
    it('is all clear for simple answers', () => {
      const result = eligibilityFromAnswers(clean());
      expect(Object.values(result).some((v) => v)).toBe(false);
    });

    it('turns any of the three other-income answers into other income', () => {
      for (const id of ['selfEmployed', 'rental', 'invest'])
        expect(eligibilityFromAnswers({ ...clean(), [id]: true }).hasOtherIncome).toBe(true);
    });

    it('flips the citizen question into "not a resident all year"', () => {
      expect(eligibilityFromAnswers({ ...clean(), isNotResidentAllYear: false }).isNotResidentAllYear).toBe(true);
      expect(eligibilityFromAnswers({ ...clean(), isNotResidentAllYear: true }).isNotResidentAllYear).toBe(false);
    });

    it('keeps the other yes answers', () => {
      expect(eligibilityFromAnswers({ ...clean(), hasMarketplaceInsurance: true }).hasMarketplaceInsurance).toBe(true);
    });
  });
});
