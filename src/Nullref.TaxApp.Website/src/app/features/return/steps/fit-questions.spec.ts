import { describe, expect, it } from 'vitest';
import { appliesWhen, fitQuestions, shownAnswer, storedAnswer } from './fit-questions';

const keys = [
  'hasOtherIncome', 'isItemizing', 'isMarriedFilingSeparatelyOrSurvivingSpouse', 'isNotResidentAllYear',
  'hasMarketplaceInsurance', 'hasAdjustmentsToIncome', 'hasNewVehicleLoanInterest', 'hasForeignAccountOrTrust',
];

describe('fitQuestions', () => {
  it('asks every situation that stops a return, once', () => {
    expect(fitQuestions.map((q) => q.key).sort()).toEqual([...keys].sort());
  });
  it('has a title and a short help line for each question', () => {
    for (const q of fitQuestions) {
      expect(q.title.length).toBeGreaterThan(10);
      expect(q.help.length).toBeGreaterThan(0);
    }
  });
});

describe('answers', () => {
  const normal = fitQuestions.find((q) => q.key === 'hasOtherIncome')!;
  const inverted = fitQuestions.find((q) => q.key === 'isNotResidentAllYear')!;

  it('stores Yes as true for a normal question', () => {
    expect(storedAnswer(normal, true)).toBe(true);
    expect(appliesWhen(normal, true)).toBe(true);
    expect(appliesWhen(normal, false)).toBe(false);
  });
  it('flips the stored value for the resident question', () => {
    expect(storedAnswer(inverted, true)).toBe(false);
    expect(storedAnswer(inverted, false)).toBe(true);
    expect(appliesWhen(inverted, false)).toBe(true);
    expect(shownAnswer(inverted, true)).toBe(false);
  });
});
