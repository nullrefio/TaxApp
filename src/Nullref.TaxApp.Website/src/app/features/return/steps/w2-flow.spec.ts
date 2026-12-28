import { describe, expect, it } from 'vitest';
import { hasOtherBoxes, w2Screens } from './w2-flow';

const empty = {
  box7SocialSecurityTips: 0,
  box8AllocatedTips: 0,
  box10DependentCareBenefits: 0,
  box12Entries: [],
  isStatutoryEmployee: false,
  isRetirementPlan: false,
  box14bOccupationCode: null,
};

describe('w2Screens', () => {
  it('uses the short path for a simple W-2', () => {
    expect(w2Screens(false, false)).toEqual([
      'employer', 'wages', 'withheld', 'medicare', 'ask-other', 'check',
    ]);
  });
  it('adds the owner question for joint returns and the other-boxes screen when needed', () => {
    expect(w2Screens(true, true)).toEqual([
      'who', 'employer', 'wages', 'withheld', 'medicare', 'ask-other', 'other', 'check',
    ]);
  });
});

describe('hasOtherBoxes', () => {
  it('is false when the skipped boxes are empty', () => {
    expect(hasOtherBoxes(empty)).toBe(false);
  });
  it.each([
    ['box 7', { box7SocialSecurityTips: 1 }],
    ['box 8', { box8AllocatedTips: 1 }],
    ['box 10', { box10DependentCareBenefits: 1 }],
    ['box 12', { box12Entries: [{ code: 'D' as const, amount: 100 }] }],
    ['statutory employee', { isStatutoryEmployee: true }],
    ['retirement plan', { isRetirementPlan: true }],
    ['box 14b', { box14bOccupationCode: '123' }],
  ])('is true for %s', (_name, patch) => {
    expect(hasOtherBoxes({ ...empty, ...patch })).toBe(true);
  });
});
