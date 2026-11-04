import { Filer, TaxReturn } from '@core/api/api.types';
import { savingsEntered, savingsWarnings, wagesForIra } from './savings-checks';

const value = (traditional: number, roth = 0, distributions = 0) => ({ traditional, roth, distributions });

describe('savings checks', () => {
  it('adds up the wages on every W-2', () => {
    const taxReturn = { w2s: [{ box1Wages: 40000 }, { box1Wages: 25000 }] } as TaxReturn;
    expect(wagesForIra(taxReturn)).toBe(65000);
  });

  it('warns when contributions are more than wages', () => {
    expect(savingsWarnings([value(5000, 3000)], 7000, [])).toHaveLength(1);
    expect(savingsWarnings([value(5000, 2000)], 7000, [])).toHaveLength(0);
  });

  it('warns that students do not get the credit, but only when something was contributed', () => {
    const student = { isFullTimeStudent: true } as Filer;
    expect(savingsWarnings([value(1000)], 20000, [student])).toHaveLength(1);
    expect(savingsWarnings([value(0)], 20000, [student])).toHaveLength(0);
  });

  it('knows whether anything was entered', () => {
    expect(savingsEntered([value(0)], 0)).toBe(false);
    expect(savingsEntered([value(0, 0, 50)], 0)).toBe(true);
    expect(savingsEntered([value(0)], 100)).toBe(true);
  });
});
