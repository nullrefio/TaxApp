import { Dependent } from '@core/api/api.types';
import { qualifiesForCare, turnedThirteen } from './credits-checks';

const child = (dateOfBirth: string, extra: Partial<Dependent> = {}) =>
  ({ dateOfBirth, monthsLivedWithFiler: 12, isPermanentlyDisabled: false, ...extra }) as Dependent;

describe('credits checks', () => {
  it('qualifies a child under 13 who lived with the filer', () => {
    expect(qualifiesForCare(child('2020-05-01'), 2026)).toBe(true);
  });

  it('does not qualify an older child, unless disabled', () => {
    expect(qualifiesForCare(child('2010-05-01'), 2026)).toBe(false);
    expect(qualifiesForCare(child('2010-05-01', { isPermanentlyDisabled: true }), 2026)).toBe(true);
  });

  it('needs more than half the year in the home', () => {
    expect(qualifiesForCare(child('2020-05-01', { monthsLivedWithFiler: 6 }), 2026)).toBe(false);
  });

  it('spots a child who turned 13 during the year', () => {
    expect(turnedThirteen(child('2013-03-01'), 2026)).toBe(true);
    expect(turnedThirteen(child('2014-03-01'), 2026)).toBe(false);
  });
});
