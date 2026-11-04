import { deriveFilingStatus } from './household.step';

describe('deriveFilingStatus', () => {
  it('is joint when married', () =>
    expect(deriveFilingStatus(true, 2, true)).toBe('MarriedFilingJointly'));
  it('is head of household only with a dependent and the home-cost answer', () => {
    expect(deriveFilingStatus(false, 1, true)).toBe('HeadOfHousehold');
    expect(deriveFilingStatus(false, 1, false)).toBe('Single');
    expect(deriveFilingStatus(false, 0, true)).toBe('Single');
  });
});
