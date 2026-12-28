import { describe, expect, it } from 'vitest';
import { ParsedW2 } from '@core/api/api.types';
import {
  blankW2Values,
  parseMoney,
  parsedFromSession,
  problemsInValues,
  toSessionW2,
  valuesFromParsed,
  valuesFromSession,
} from './w2-values';

const parsed: ParsedW2 = {
  taxYear: 2025,
  employee: {
    firstName: 'Avery',
    lastName: 'Alvarez',
    ssn: '971114452',
    ssnLast4: '4452',
    state: 'TX',
  },
  employer: { name: 'Acme', ein: '12-3456789' },
  box1Wages: 52000.5,
  box2FederalTaxWithheld: 4000,
  box7SocialSecurityTips: 0,
  box8AllocatedTips: 0,
  box10DependentCareBenefits: 0,
  box12Entries: [{ code: 'D', amount: 1200 }],
  isStatutoryEmployee: false,
  hasRetirementPlan: true,
  hasThirdPartySickPay: false,
  warnings: [],
};

describe('parseMoney', () => {
  it('reads dollars with signs and commas', () => {
    expect(parseMoney('$52,000.50')).toBe(52000.5);
    expect(parseMoney('0')).toBe(0);
    expect(parseMoney('')).toBeNull();
    expect(parseMoney('12abc')).toBeNaN();
    expect(parseMoney('-5')).toBeNaN();
  });
});

describe('W-2 values', () => {
  it('never carries a Social Security number from the parsed W-2', () => {
    const json =
      JSON.stringify(valuesFromParsed(parsed)) +
      JSON.stringify(toSessionW2(valuesFromParsed(parsed)));
    expect(json).not.toContain('971114452');
    expect(json).not.toContain('4452');
    expect(json.toLowerCase()).not.toContain('ssn');
  });

  it('round-trips through the saved shape', () => {
    const saved = toSessionW2(valuesFromParsed(parsed));
    expect(saved.box1Wages).toBe(52000.5);
    expect(saved.box12Entries).toEqual([{ code: 'D', amount: 1200 }]);
    expect(valuesFromSession(saved).box1).toBe('52000.5');
    expect(parsedFromSession(saved).employee.ssn).toBeNull();
    expect(parsedFromSession(saved).employee.ssnLast4).toBeNull();
  });

  it('pads Box 12 to four lines and keeps only complete lines when saving', () => {
    const values = valuesFromParsed(parsed);
    expect(values.box12).toHaveLength(4);
    values.box12[1] = { code: 'W', amount: '' };
    expect(toSessionW2(values).box12Entries).toHaveLength(1);
  });

  it('explains what is missing or wrong', () => {
    expect(problemsInValues(blankW2Values())).toEqual(
      expect.arrayContaining([
        'Enter your first and last name.',
        "Enter your employer's name.",
        'Enter the wages from Box 1.',
      ]),
    );
    const bad = valuesFromParsed(parsed);
    bad.box2 = 'lots';
    bad.state = 'Texas';
    bad.box12[1] = { code: '', amount: '5' };
    const problems = problemsInValues(bad);
    expect(problems).toContain('Box 2 must be a dollar amount, like 52000.50.');
    expect(problems).toContain('The state must be 2 letters, like TX.');
    expect(problems).toContain('Box 12 line 2 needs a code, like D.');
    expect(problemsInValues(valuesFromParsed(parsed))).toEqual([]);
  });
});
