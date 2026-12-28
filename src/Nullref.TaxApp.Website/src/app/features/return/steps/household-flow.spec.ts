import { describe, expect, it } from 'vitest';
import { householdScreens } from './household-flow';

describe('householdScreens', () => {
  it('is short for a single person with no dependents', () => {
    expect(householdScreens(false, false, 0)).toEqual(['married', 'you', 'you-more', 'kids']);
  });
  it('adds the spouse screens when married', () => {
    expect(householdScreens(true, false, 0)).toEqual([
      'married', 'you', 'you-more', 'spouse', 'spouse-more', 'kids',
    ]);
  });
  it('adds dependents, then the home questions for an unmarried filer', () => {
    expect(householdScreens(false, true, 1)).toEqual([
      'married', 'you', 'you-more', 'kids', 'dependents', 'home',
    ]);
  });
  it('skips the home questions when married', () => {
    expect(householdScreens(true, true, 2)).not.toContain('home');
  });
  it('skips the home questions until a dependent exists', () => {
    expect(householdScreens(false, true, 0)).not.toContain('home');
  });
});
