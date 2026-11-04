import { Dependent } from '@core/api/api.types';

const birthYear = (dependent: Dependent) => Number(dependent.dateOfBirth.slice(0, 4));

/** A dependent can be a qualifying person for the care credit: under 13 at year end, or disabled, and living with the filer over half the year. */
export function qualifiesForCare(dependent: Dependent, taxYear: number): boolean {
  if (dependent.monthsLivedWithFiler < 7) return false;
  return dependent.isPermanentlyDisabled || birthYear(dependent) > taxYear - 13;
}

/** A child born in the year they turn 13 only counts for care before the birthday, which this wizard cannot split. */
export function turnedThirteen(dependent: Dependent, taxYear: number): boolean {
  return !dependent.isPermanentlyDisabled && birthYear(dependent) === taxYear - 13;
}
