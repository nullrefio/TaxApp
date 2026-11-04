import { Box12Code, W2Fields } from '@core/api/api.types';

export interface W2Check {
  kind: 'stop' | 'warning';
  message: string;
}

const blockedBox12: readonly Box12Code[] = ['A', 'B', 'M', 'N', 'W'];

/**
 * Inline checks while the filer types a W-2. A stop means the wizard cannot file this return; a warning is a
 * likely typing slip. The API repeats the stops on save, so these only make the reason visible sooner.
 */
export function checkW2(
  w2: Pick<
    W2Fields,
    | 'box1Wages'
    | 'box2FederalTaxWithheld'
    | 'box3SocialSecurityWages'
    | 'box4SocialSecurityTaxWithheld'
    | 'box5MedicareWages'
    | 'box6MedicareTaxWithheld'
    | 'box8AllocatedTips'
    | 'box10DependentCareBenefits'
    | 'isStatutoryEmployee'
    | 'box12Entries'
  >,
): W2Check[] {
  const checks: W2Check[] = [];

  if (w2.box8AllocatedTips > 0)
    checks.push({
      kind: 'stop',
      message: 'Box 8 (allocated tips) needs Form 4137, which this wizard does not handle.',
    });
  if (w2.box10DependentCareBenefits > 0)
    checks.push({
      kind: 'stop',
      message:
        'Box 10 (dependent care benefits) needs Form 2441, which this wizard does not handle.',
    });
  if (w2.isStatutoryEmployee)
    checks.push({
      kind: 'stop',
      message: 'Box 13 statutory employee needs Schedule C, which this wizard does not handle.',
    });
  for (const entry of w2.box12Entries)
    if (blockedBox12.includes(entry.code))
      checks.push({
        kind: 'stop',
        message: `Box 12 code ${entry.code} needs Form 8889 or Schedule 2, which this wizard does not handle.`,
      });

  if (w2.box2FederalTaxWithheld > w2.box1Wages)
    checks.push({
      kind: 'warning',
      message: 'Box 2 (federal tax withheld) is more than box 1 (wages). Check both boxes.',
    });

  const socialSecurityBase =
    w2.box3SocialSecurityWages > 0 ? w2.box3SocialSecurityWages : w2.box1Wages;
  if (
    w2.box4SocialSecurityTaxWithheld > 0 &&
    Math.abs(w2.box4SocialSecurityTaxWithheld - socialSecurityBase * 0.062) >
      Math.max(5, socialSecurityBase * 0.062 * 0.1)
  )
    checks.push({
      kind: 'warning',
      message:
        'Box 4 is usually 6.2% of the Social Security wages in box 3. Check it against your W-2.',
    });

  const medicareBase = w2.box5MedicareWages > 0 ? w2.box5MedicareWages : w2.box1Wages;
  if (
    w2.box6MedicareTaxWithheld > 0 &&
    Math.abs(w2.box6MedicareTaxWithheld - medicareBase * 0.0145) >
      Math.max(5, medicareBase * 0.0145 * 0.1)
  )
    checks.push({
      kind: 'warning',
      message: 'Box 6 is usually 1.45% of the Medicare wages in box 5. Check it against your W-2.',
    });

  return checks;
}
