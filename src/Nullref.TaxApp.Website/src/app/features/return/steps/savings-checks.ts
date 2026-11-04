import { Filer, TaxReturn } from '@core/api/api.types';

export interface SavingsValue {
  traditional: number;
  roth: number;
  distributions: number;
}

/** Wages that support IRA contributions: the couple's together on a joint return, otherwise the filer's own. */
export function wagesForIra(taxReturn: TaxReturn): number {
  return taxReturn.w2s.reduce((sum, w) => sum + w.box1Wages, 0);
}

/** Plain-language notes shown beside the form. The server and engine remain the authority. */
export function savingsWarnings(
  values: SavingsValue[],
  wages: number,
  students: Filer[],
): string[] {
  const warnings: string[] = [];
  const total = values.reduce((sum, v) => sum + v.traditional + v.roth, 0);
  if (total > wages) {
    warnings.push(
      'IRA contributions cannot be more than the wages on your W-2s. The excess needs Form 5329, which this wizard does not prepare.',
    );
  }
  const contributing = students.filter((f) => f.isFullTimeStudent);
  if (total > 0 && contributing.length > 0) {
    warnings.push('Full-time students are not eligible for the retirement savings contributions credit.');
  }
  return warnings;
}

export function savingsEntered(values: SavingsValue[], studentLoanInterest: number): boolean {
  return studentLoanInterest > 0 || values.some((v) => v.traditional > 0 || v.roth > 0 || v.distributions > 0);
}
