import { deriveFilingStatus } from './household.step';

describe('deriveFilingStatus', () => {
  it('is joint when married', () =>
    expect(deriveFilingStatus(true, 2, true)).toBe('MarriedFilingJointly'));
  it('is qualifying surviving spouse with a dependent and a death in the last two years', () => {
    expect(deriveFilingStatus(false, 1, true, 2025)).toBe('QualifyingSurvivingSpouse');
    expect(deriveFilingStatus(false, 0, false, 2025)).toBe('Single');
    expect(deriveFilingStatus(true, 1, false, 2025)).toBe('MarriedFilingJointly');
  });
  it('is head of household only with a dependent and the home-cost answer', () => {
    expect(deriveFilingStatus(false, 1, true)).toBe('HeadOfHousehold');
    expect(deriveFilingStatus(false, 1, false)).toBe('Single');
    expect(deriveFilingStatus(false, 0, true)).toBe('Single');
  });
});
