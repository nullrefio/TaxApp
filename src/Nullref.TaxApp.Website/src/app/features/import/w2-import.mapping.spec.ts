import { ParsedW2 } from '@core/api/api.types';
import {
  blockersInW2,
  isValidBirthDate,
  leftOutBox12,
  missingFromW2,
  toFilerWrite,
  toUpdateReturn,
  toW2Fields,
} from './w2-import.mapping';

const parsed = (overrides: Partial<ParsedW2> = {}): ParsedW2 => ({
  taxYear: 2026,
  employee: {
    firstName: 'Avery',
    lastName: 'Alvarez',
    ssn: '971114452',
    ssnLast4: '4452',
    addressLine1: '114 Demo Street',
    city: 'Austin',
    state: 'TX',
    postalCode: '78701',
  },
  employer: { name: 'Lone Star Medical Center', ein: '94-1281284' },
  box1Wages: 83670,
  box2FederalTaxWithheld: 9673.17,
  box3SocialSecurityWages: 88200,
  box4SocialSecurityTaxWithheld: 5468.4,
  box5MedicareWages: 88200,
  box6MedicareTaxWithheld: 1278.9,
  box7SocialSecurityTips: 0,
  box8AllocatedTips: 0,
  box10DependentCareBenefits: 0,
  box12Entries: [
    { code: 'D', amount: 4410 },
    { code: 'DD', amount: 9600 },
  ],
  isStatutoryEmployee: false,
  hasRetirementPlan: true,
  hasThirdPartySickPay: false,
  warnings: [],
  ...overrides,
});

describe('w2 import mapping', () => {
  it('reports nothing missing for a complete W-2', () => {
    expect(missingFromW2(parsed())).toEqual([]);
  });

  it('names what could not be read', () => {
    const result = missingFromW2(
      parsed({ box1Wages: null, employer: { name: '' }, employee: { firstName: '', lastName: '' } }),
    );
    expect(result).toEqual(['the employer name', 'your name', 'box 1 (wages)']);
  });

  it('carries the supported box 12 codes and reports the rest as left out', () => {
    const fields = toW2Fields(parsed(), 'Primary');
    expect(fields.box12Entries.map((e) => e.code)).toEqual(['D', 'DD']);
    expect(leftOutBox12(parsed())).toEqual([]);
    expect(leftOutBox12(parsed({ box12Entries: [{ code: 'D', amount: 100 }, { code: 'H', amount: 50 }] }))).toEqual(['H']);
  });

  it('keeps box 12 codes the wizard knows', () => {
    const fields = toW2Fields(parsed({ box12Entries: [{ code: 'TT', amount: 1200 }] }), 'Spouse');
    expect(fields.filerRole).toBe('Spouse');
    expect(fields.box12Entries).toEqual([{ code: 'TT', amount: 1200 }]);
  });

  it('copies the boxes and employer onto the W-2', () => {
    const fields = toW2Fields(parsed(), 'Primary');
    expect(fields).toMatchObject({
      employerName: 'Lone Star Medical Center',
      employerEin: '94-1281284',
      box1Wages: 83670,
      box2FederalTaxWithheld: 9673.17,
      box6MedicareTaxWithheld: 1278.9,
    });
  });

  it('blocks W-2s the wizard would stop on', () => {
    expect(blockersInW2(parsed())).toEqual([]);
    expect(blockersInW2(parsed({ box12Entries: [{ code: 'A', amount: 1000 }] }))[0]).toContain('code A');
    expect(blockersInW2(parsed({ isStatutoryEmployee: true }))[0]).toContain('Statutory employee');
    expect(blockersInW2(parsed({ box8AllocatedTips: 50 }))[0]).toContain('Box 8');
    expect(blockersInW2(parsed({ box10DependentCareBenefits: 50 }))[0]).toContain('Box 10');
  });

  it('builds the filer with the SSN from the W-2, or null when masked', () => {
    expect(toFilerWrite(parsed(), 'Primary', '1985-06-01')).toMatchObject({
      role: 'Primary',
      firstName: 'Avery',
      dateOfBirth: '1985-06-01',
      ssn: '971114452',
      isBlind: false,
      canBeClaimedAsDependent: false,
      isEligibleEducator: false,
      educatorExpenses: 0,
      isFullTimeStudent: false,
      hasWorkValidSsn: true,
      traditionalIraContribution: 0,
      rothIraContribution: 0,
      retirementDistributionsTestingPeriod: 0,
      educationExpenses: 0,
      educationTaxFreeAssistance: 0,
      educationClaimsAotc: false,
    });
    const masked = parsed({ employee: { firstName: 'A', lastName: 'B', ssn: null, ssnLast4: '1234' } });
    expect(toFilerWrite(masked, 'Primary', '1985-06-01').ssn).toBeNull();
  });

  it('uses the W-2 address and falls back to Unknown for a state it cannot match', () => {
    expect(toUpdateReturn(parsed(), 'Single')).toMatchObject({
      filingStatus: 'Single',
      addressLine1: '114 Demo Street',
      state: 'TX',
      postalCode: '78701',
      clearBankInfo: false,
    });
    const odd = parsed({ employee: { firstName: 'A', lastName: 'B', state: 'ZZ' } });
    expect(toUpdateReturn(odd, 'Single').state).toBe('Unknown');
  });

  it('validates birth dates', () => {
    const today = new Date('2026-11-04T00:00:00Z');
    expect(isValidBirthDate('1985-06-01', today)).toBe(true);
    expect(isValidBirthDate('2026-11-05', today)).toBe(false);
    expect(isValidBirthDate('1985-02-30', today)).toBe(false);
    expect(isValidBirthDate('06/01/1985', today)).toBe(false);
    expect(isValidBirthDate('1850-01-01', today)).toBe(false);
    expect(isValidBirthDate('', today)).toBe(false);
  });
});
