export type HouseholdScreen =
  | 'married'
  | 'you'
  | 'you-more'
  | 'spouse'
  | 'spouse-more'
  | 'kids'
  | 'dependents'
  | 'home';

/**
 * Screens in order. The spouse screens show only when married. The dependents screen shows only when the filer says they
 * support someone. The home screen (head of household, surviving spouse) shows only for an unmarried filer with dependents.
 */
export function householdScreens(married: boolean, hasKids: boolean, dependentCount: number): HouseholdScreen[] {
  return [
    'married',
    'you',
    'you-more',
    ...(married ? (['spouse', 'spouse-more'] as const) : []),
    'kids',
    ...(hasKids ? (['dependents'] as const) : []),
    ...(!married && hasKids && dependentCount > 0 ? (['home'] as const) : []),
  ];
}
