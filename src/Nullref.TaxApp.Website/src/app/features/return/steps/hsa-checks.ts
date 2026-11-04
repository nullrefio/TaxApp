import { HsaCoverage, HsaWrite } from '@core/api/api.types';

export interface HsaFormValue {
  months: HsaCoverage[];
  personal: number;
  distributions: number;
  expenses: number;
  disabled: boolean;
  share: number;
}

/** Builds the API shape from the form. Expenses cannot exceed the money taken out, and with no withdrawals they are 0. */
export function hsaFromForm(v: HsaFormValue): HsaWrite {
  return {
    monthlyCoverage: v.months,
    personalContributions: v.personal,
    distributions: v.distributions,
    qualifiedExpensesPaid: v.distributions > 0 ? Math.min(v.expenses, v.distributions) : 0,
    familyLimitShare: v.share,
    isDisabled: v.distributions > 0 ? v.disabled : false,
  };
}

/** A likely slip: typing the employer's code W amount again as the person's own contribution. */
export function hsaWarnings(personal: number, employerCodeW: number): string[] {
  return employerCodeW > 0 && personal > 0 && Math.abs(personal - employerCodeW) < 0.005
    ? [
        'Your own contribution equals the employer amount on the W-2 (code W). Employer contributions are already counted; enter only deposits you made yourself.',
      ]
    : [];
}
