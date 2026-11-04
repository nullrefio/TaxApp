import { IncomeDocument } from '@core/api/api.types';
import { checkIncomeDocument, summarize } from './income-checks';

const zero = {
  section199ADividends: 0,
  foreignTaxPaid: 0,
  ordinaryDividends: 0,
  qualifiedDividends: 0,
  includesPriorYearLumpSum: false,
  netBenefits: 0,
  grossDistribution: 0,
  taxableAmount: 0,
  basisReportedToIrs: true,
  hasAdjustments: false,
};

describe('income document checks', () => {
  it('stops dividends with REIT or foreign tax boxes', () => {
    expect(checkIncomeDocument('Dividends', { ...zero, section199ADividends: 10 })).toHaveLength(1);
    expect(checkIncomeDocument('Dividends', { ...zero, foreignTaxPaid: 10 })).toHaveLength(1);
    expect(checkIncomeDocument('Dividends', { ...zero, ordinaryDividends: 50, qualifiedDividends: 40 })).toEqual([]);
  });

  it('catches qualified dividends above ordinary dividends', () => {
    expect(checkIncomeDocument('Dividends', { ...zero, ordinaryDividends: 50, qualifiedDividends: 60 })).toHaveLength(1);
  });

  it('needs Social Security benefits and refuses a lump sum', () => {
    expect(checkIncomeDocument('SocialSecurity', zero)).toHaveLength(1);
    expect(checkIncomeDocument('SocialSecurity', { ...zero, netBenefits: 1000, includesPriorYearLumpSum: true })).toHaveLength(1);
    expect(checkIncomeDocument('SocialSecurity', { ...zero, netBenefits: 1000 })).toEqual([]);
  });

  it('catches a taxable amount above the gross distribution', () => {
    expect(checkIncomeDocument('Retirement', { ...zero, grossDistribution: 100, taxableAmount: 200 })).toHaveLength(1);
  });

  it('summarizes each kind', () => {
    const base = {
      incomeDocumentId: 'd', filerRole: 'Primary', payerName: 'P', federalTaxWithheld: 0, taxableInterest: 12,
      taxExemptInterest: 0, earlyWithdrawalPenalty: 0, ordinaryDividends: 0, qualifiedDividends: 0,
      capitalGainDistributions: 0, netBenefits: 0, isIra: true, grossDistribution: 500, taxableAmount: 400,
      distributionCode: 'Normal', unemploymentAmount: 0,
    } as const;
    expect(summarize({ ...base, kind: 'Interest' } as IncomeDocument)).toContain('$12');
    expect(summarize({ ...base, kind: 'Retirement' } as IncomeDocument)).toContain('IRA');
  });

  it('stops sales whose basis was not reported or that are adjusted', () => {
    expect(checkIncomeDocument('Sale', zero)).toEqual([]);
    expect(checkIncomeDocument('Sale', { ...zero, basisReportedToIrs: false })).toHaveLength(1);
    expect(checkIncomeDocument('Sale', { ...zero, hasAdjustments: true })).toHaveLength(1);
  });
});
