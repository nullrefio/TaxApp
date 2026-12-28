import { W2Fields } from '@core/api/api.types';

/** The screens of the guided W-2 flow, one small question each. */
export type W2Screen =
  | 'who'
  | 'employer'
  | 'wages'
  | 'withheld'
  | 'medicare'
  | 'ask-other'
  | 'other'
  | 'check';

/** Screens in order. 'who' shows only for joint returns; 'other' only when the filer says other boxes have something. */
export function w2Screens(joint: boolean, hasOther: boolean): W2Screen[] {
  return [
    ...(joint ? (['who'] as const) : []),
    'employer',
    'wages',
    'withheld',
    'medicare',
    'ask-other',
    ...(hasOther ? (['other'] as const) : []),
    'check',
  ];
}

/** True when a W-2 has anything in the boxes the short path skips (7, 8, 10, 12, 13, 14b). */
export function hasOtherBoxes(
  w2: Pick<
    W2Fields,
    | 'box7SocialSecurityTips'
    | 'box8AllocatedTips'
    | 'box10DependentCareBenefits'
    | 'box12Entries'
    | 'isStatutoryEmployee'
    | 'isRetirementPlan'
    | 'box14bOccupationCode'
  >,
): boolean {
  return (
    w2.box7SocialSecurityTips > 0 ||
    w2.box8AllocatedTips > 0 ||
    w2.box10DependentCareBenefits > 0 ||
    w2.box12Entries.length > 0 ||
    w2.isStatutoryEmployee ||
    w2.isRetirementPlan ||
    !!w2.box14bOccupationCode
  );
}
