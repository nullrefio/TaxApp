import { TaxReturn } from '@core/api/api.types';
import { firstUnfinishedStep, isStepOpen, nextStep, previousStep } from './wizard-steps';

const base = (over: Partial<TaxReturn> = {}): TaxReturn => ({
  taxReturnId: 'r1',
  taxYear: 2026,
  status: 'Draft',
  filingStatus: 'Unknown',
  eligibility: {
    hasOtherIncome: false,
    hasMultipleW2PerPerson: false,
    canBeClaimedAsDependent: false,
    isMarriedFilingSeparatelyOrSurvivingSpouse: false,
    isNotResidentAllYear: false,
    hasMarketplaceInsurance: false,
    hasAdjustmentsToIncome: false,
    hasDependentCareCosts: false,
    hasEducationCredit: false,
    isItemizing: false,
    hasNewVehicleLoanInterest: false,
    hasEstimatedPaymentsOrAppliedRefund: false,
    hasForeignAccountOrTrust: false,
  },
  charitableCashGifts: 0,
  estimatedPayments: 0,
  studentLoanInterest: 0,
  shortTermCapitalLossCarryover: 0,
  longTermCapitalLossCarryover: 0,
  state: 'Unknown',
  hasDirectDeposit: false,
  filers: [],
  dependents: [],
  w2s: [],
  incomeDocuments: [],
  ...over,
});

const filer = {
  filerId: 'f1',
  role: 'Primary' as const,
  firstName: 'A',
  lastName: 'B',
  dateOfBirth: '1990-01-01',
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
};

describe('wizard steps', () => {
  it('starts at fit until eligibility is checked, then household', () => {
    expect(firstUnfinishedStep(base(), false)).toBe('fit');
    expect(firstUnfinishedStep(base(), true)).toBe('household');
  });

  it('asks for a W-2 once the household is saved, then goes to review', () => {
    const household = base({ filingStatus: 'Single', filers: [filer] });
    expect(firstUnfinishedStep(household, false)).toBe('w2');
    expect(firstUnfinishedStep({ ...household, w2s: [{ box12Entries: [] } as never] }, false)).toBe('review');
  });

  it('asks for HSA details when a W-2 shows code W and that person has none', () => {
    const household = base({ filingStatus: 'Single', filers: [filer] });
    const w2 = { filerRole: 'Primary', box12Entries: [{ code: 'W', amount: 500 }] } as never;
    expect(firstUnfinishedStep({ ...household, w2s: [w2] }, false)).toBe('hsa');
    const hsa = { monthlyCoverage: Array(12).fill('SelfOnly') } as never;
    expect(firstUnfinishedStep({ ...household, filers: [{ ...filer, hsa }], w2s: [w2] }, false)).toBe('review');
  });

  it('lets other income documents stand in for a W-2', () => {
    const household = base({ filingStatus: 'Single', filers: [filer], incomeDocuments: [{} as never] });
    expect(firstUnfinishedStep(household, false)).toBe('review');
    expect(isStepOpen('print', household, false)).toBe(true);
  });

  it('opens the income step before any income exists', () => {
    const household = base({ filingStatus: 'Single', filers: [filer] });
    expect(isStepOpen('income', household, false)).toBe(true);
    expect(isStepOpen('hsa', household, false)).toBe(false);
  });

  it('keeps later steps closed until their inputs exist', () => {
    const empty = base();
    expect(isStepOpen('fit', empty, false)).toBe(true);
    expect(isStepOpen('household', empty, false)).toBe(false);
    expect(isStepOpen('household', empty, true)).toBe(true);
    expect(isStepOpen('w2', empty, true)).toBe(false);
    const withHousehold = base({ filingStatus: 'Single', filers: [filer] });
    expect(isStepOpen('w2', withHousehold, false)).toBe(true);
    expect(isStepOpen('review', withHousehold, false)).toBe(false);
    expect(isStepOpen('print', { ...withHousehold, w2s: [{ box12Entries: [] } as never] }, false)).toBe(true);
  });

  it('walks forward and back', () => {
    expect(nextStep('fit')).toBe('household');
    expect(nextStep('w2')).toBe('income');
    expect(nextStep('income')).toBe('hsa');
    expect(nextStep('print')).toBeNull();
    expect(previousStep('household')).toBe('fit');
    expect(previousStep('fit')).toBeNull();
  });
});
