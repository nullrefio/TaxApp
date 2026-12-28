// Hand-written mirror of the API models in Services.Core. Replace with the generated client (src/app/api) once
// swagger.json is committed: see AGENTS.md. Enums travel as names; dates as yyyy-MM-dd.

export type FilingStatus =
  'Unknown' | 'Single' | 'MarriedFilingJointly' | 'HeadOfHousehold' | 'QualifyingSurvivingSpouse';
export type ReturnStatus = 'Draft' | 'Ready' | 'Printed';
export type FilerRole = 'Primary' | 'Spouse';
export type DependentRelationship =
  | 'Child'
  | 'Stepchild'
  | 'FosterChild'
  | 'Sibling'
  | 'DescendantOfChildOrSibling'
  | 'Parent'
  | 'OtherRelative';
export type Box12Code =
  | 'A'
  | 'B'
  | 'M'
  | 'N'
  | 'W'
  | 'TP'
  | 'TT'
  | 'C'
  | 'D'
  | 'E'
  | 'F'
  | 'G'
  | 'S'
  | 'J'
  | 'P'
  | 'V'
  | 'Y'
  | 'AA'
  | 'BB'
  | 'DD'
  | 'EE';
export type TaxForm = 'Form1040' | 'Schedule1A' | 'Schedule8812';

export interface ListItems<T> {
  items: T[];
}

export interface Account {
  accountId: string;
  email: string;
  isEmailVerified: boolean;
}
export interface Token {
  accessToken: string;
  expiresTimestamp: string;
  account: Account;
}
export interface Credentials {
  email: string;
  password: string;
}

export interface EligibilityAnswers {
  hasOtherIncome: boolean;
  hasMultipleW2PerPerson: boolean;
  canBeClaimedAsDependent: boolean;
  isMarriedFilingSeparatelyOrSurvivingSpouse: boolean;
  isNotResidentAllYear: boolean;
  hasMarketplaceInsurance: boolean;
  hasAdjustmentsToIncome: boolean;
  hasDependentCareCosts: boolean;
  hasEducationCredit: boolean;
  isItemizing: boolean;
  hasNewVehicleLoanInterest: boolean;
  hasEstimatedPaymentsOrAppliedRefund: boolean;
  hasForeignAccountOrTrust: boolean;
}
export interface GateStop {
  reason: string;
  title: string;
  formsNeeded: string;
}
export interface EligibilityResult {
  isEligible: boolean;
  stops: GateStop[];
}

export type HsaCoverage = 'None' | 'SelfOnly' | 'Family';
export interface HsaWrite {
  /** Twelve entries, January first. */
  monthlyCoverage: HsaCoverage[];
  personalContributions: number;
  distributions: number;
  qualifiedExpensesPaid: number;
  familyLimitShare: number;
  isDisabled: boolean;
}
export type Hsa = HsaWrite;
export interface Filer {
  filerId: string;
  role: FilerRole;
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  isBlind: boolean;
  canBeClaimedAsDependent: boolean;
  isEligibleEducator: boolean;
  educatorExpenses: number;
  isFullTimeStudent: boolean;
  hasWorkValidSsn: boolean;
  traditionalIraContribution: number;
  rothIraContribution: number;
  retirementDistributionsTestingPeriod: number;
  educationExpenses: number;
  educationTaxFreeAssistance: number;
  educationClaimsAotc: boolean;
  hsa?: Hsa | null;
  occupation?: string | null;
  ssnLast4?: string | null;
}
export interface FilerWrite {
  role: FilerRole;
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  isBlind: boolean;
  canBeClaimedAsDependent: boolean;
  isEligibleEducator: boolean;
  educatorExpenses: number;
  isFullTimeStudent: boolean;
  hasWorkValidSsn: boolean;
  traditionalIraContribution: number;
  rothIraContribution: number;
  retirementDistributionsTestingPeriod: number;
  educationExpenses: number;
  educationTaxFreeAssistance: number;
  educationClaimsAotc: boolean;
  hsa?: HsaWrite | null;
  occupation?: string | null;
  ssn?: string | null;
}
export interface Dependent {
  dependentId: string;
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  relationship: DependentRelationship;
  monthsLivedWithFiler: number;
  hasWorkValidSsn: boolean;
  isFullTimeStudent: boolean;
  isPermanentlyDisabled: boolean;
  couldBeClaimedByOther: boolean;
  educationExpenses: number;
  educationTaxFreeAssistance: number;
  educationClaimsAotc: boolean;
  dependentCareExpenses: number;
  ssnLast4?: string | null;
}
export interface DependentWrite {
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  relationship: DependentRelationship;
  monthsLivedWithFiler: number;
  hasWorkValidSsn: boolean;
  isFullTimeStudent: boolean;
  isPermanentlyDisabled: boolean;
  couldBeClaimedByOther: boolean;
  educationExpenses: number;
  educationTaxFreeAssistance: number;
  educationClaimsAotc: boolean;
  dependentCareExpenses: number;
  ssn?: string | null;
}
export interface Box12Entry {
  code: Box12Code;
  amount: number;
}
export interface W2Fields {
  filerRole: FilerRole;
  employerName: string;
  employerEin?: string | null;
  box1Wages: number;
  box2FederalTaxWithheld: number;
  box3SocialSecurityWages: number;
  box4SocialSecurityTaxWithheld: number;
  box5MedicareWages: number;
  box6MedicareTaxWithheld: number;
  box7SocialSecurityTips: number;
  box8AllocatedTips: number;
  box10DependentCareBenefits: number;
  isStatutoryEmployee: boolean;
  /** Box 13 retirement plan. */
  isRetirementPlan: boolean;
  box14bOccupationCode?: string | null;
  box12Entries: Box12Entry[];
}
export interface W2 extends W2Fields {
  w2Id: string;
}

export type IncomeDocumentKind =
  'Interest' | 'Dividends' | 'SocialSecurity' | 'Retirement' | 'Unemployment' | 'Sale';
export type RetirementDistributionCode =
  | 'Normal'
  | 'Rollover'
  | 'EarlyNoException'
  | 'EarlyWithException'
  | 'Disability'
  | 'Death'
  | 'QualifiedRoth';
/** Only the boxes of the chosen kind are used; the API ignores the rest. */
export interface IncomeDocumentFields {
  filerRole: FilerRole;
  kind: IncomeDocumentKind;
  payerName: string;
  federalTaxWithheld: number;
  taxableInterest: number;
  taxExemptInterest: number;
  earlyWithdrawalPenalty: number;
  ordinaryDividends: number;
  qualifiedDividends: number;
  capitalGainDistributions: number;
  section199ADividends: number;
  foreignTaxPaid: number;
  netBenefits: number;
  includesPriorYearLumpSum: boolean;
  isIra: boolean;
  grossDistribution: number;
  taxableAmount: number;
  distributionCode: RetirementDistributionCode;
  unemploymentAmount: number;
  proceeds: number;
  costBasis: number;
  isLongTerm: boolean;
  basisReportedToIrs: boolean;
  hasAdjustments: boolean;
}
export interface IncomeDocument extends Omit<
  IncomeDocumentFields,
  'section199ADividends' | 'foreignTaxPaid' | 'includesPriorYearLumpSum'
> {
  incomeDocumentId: string;
}

export interface TaxReturnSummary {
  taxReturnId: string;
  taxYear: number;
  status: ReturnStatus;
  filingStatus: FilingStatus;
}
export interface TaxReturn extends TaxReturnSummary {
  /** True once the fit check was answered with nothing stopping the return. */
  isFitConfirmed?: boolean;
  eligibility: EligibilityAnswers;
  charitableCashGifts: number;
  estimatedPayments: number;
  studentLoanInterest: number;
  shortTermCapitalLossCarryover: number;
  longTermCapitalLossCarryover: number;
  spouseYearOfDeath?: number | null;
  addressLine1?: string | null;
  addressLine2?: string | null;
  city?: string | null;
  state: string;
  postalCode?: string | null;
  hasDirectDeposit: boolean;
  filers: Filer[];
  dependents: Dependent[];
  w2s: W2[];
  incomeDocuments: IncomeDocument[];
}
export interface UpdateTaxReturn {
  filingStatus: FilingStatus;
  charitableCashGifts: number;
  estimatedPayments: number;
  studentLoanInterest: number;
  shortTermCapitalLossCarryover: number;
  longTermCapitalLossCarryover: number;
  spouseYearOfDeath?: number | null;
  addressLine1?: string | null;
  addressLine2?: string | null;
  city?: string | null;
  state: string;
  postalCode?: string | null;
  routingNumber?: string | null;
  accountNumber?: string | null;
  clearBankInfo: boolean;
}

export interface CalculationLine {
  lineId: string;
  form: TaxForm;
  label: string;
  amount: number;
  explanation: string;
}
export interface Calculation {
  /** Why this return can be worked out but not printed yet; absent when it can be. */
  printBlocker?: string | null;
  calculationId: string;
  calculatedTimestamp: string;
  rulesVersion: string;
  isStale: boolean;
  refundAmount: number;
  amountOwed: number;
  lines: CalculationLine[];
}
export interface TaxYear {
  taxYear: number;
  isFinal: boolean;
  standardDeductionSingle: number;
  standardDeductionMarriedFilingJointly: number;
  standardDeductionHeadOfHousehold: number;
  seniorAge: number;
  charitableCapSingle: number;
  charitableCapMarriedFilingJointly: number;
  childTaxCreditPerChild: number;
}

/** What the API read from an uploaded W-2 PDF. Nothing is saved until the person confirms. */
export interface ParsedW2 {
  taxYear?: number | null;
  employee: {
    firstName: string;
    middleInitial?: string | null;
    lastName: string;
    ssn?: string | null;
    ssnLast4?: string | null;
    addressLine1?: string | null;
    city?: string | null;
    state?: string | null;
    postalCode?: string | null;
  };
  employer: {
    name: string;
    ein?: string | null;
    addressLine1?: string | null;
    cityStateZip?: string | null;
  };
  box1Wages?: number | null;
  box2FederalTaxWithheld?: number | null;
  box3SocialSecurityWages?: number | null;
  box4SocialSecurityTaxWithheld?: number | null;
  box5MedicareWages?: number | null;
  box6MedicareTaxWithheld?: number | null;
  box7SocialSecurityTips: number;
  box8AllocatedTips: number;
  box10DependentCareBenefits: number;
  box12Entries: { code: string; amount: number }[];
  isStatutoryEmployee: boolean;
  hasRetirementPlan: boolean;
  hasThirdPartySickPay: boolean;
  warnings: string[];
}

/** A 400 or 422 body: field errors keyed by property name, or a list of messages. */
export interface ApiProblem {
  status: number;
  messages: string[];
  fields: Record<string, string[]>;
}

/** The values of one W-2 as the person confirmed them. There is deliberately no Social Security number anywhere in this shape. */
export interface SessionW2Write {
  taxYear?: number | null;
  employeeFirstName: string;
  employeeMiddleInitial?: string | null;
  employeeLastName: string;
  employeeAddressLine1?: string | null;
  employeeCity?: string | null;
  employeeState?: string | null;
  employeePostalCode?: string | null;
  employerName: string;
  employerEin?: string | null;
  employerAddressLine1?: string | null;
  employerCityStateZip?: string | null;
  box1Wages?: number | null;
  box2FederalTaxWithheld?: number | null;
  box3SocialSecurityWages?: number | null;
  box4SocialSecurityTaxWithheld?: number | null;
  box5MedicareWages?: number | null;
  box6MedicareTaxWithheld?: number | null;
  box7SocialSecurityTips: number;
  box8AllocatedTips: number;
  box10DependentCareBenefits: number;
  box12Entries: { code: string; amount: number }[];
  isStatutoryEmployee: boolean;
  hasRetirementPlan: boolean;
  hasThirdPartySickPay: boolean;
}

export interface SessionW2 extends SessionW2Write {
  browserSessionW2Id: string;
}

/** What a visitor without an account has saved: the quiz answers and the W-2s they checked. */
export interface BrowserSessionData {
  expiresTimestamp: string;
  isClaimed: boolean;
  answers: { yesNo: Record<string, boolean>; jobCount: number | null };
  w2List: SessionW2[];
}

export interface BrowserSessionStarted {
  token: string;
  expiresTimestamp: string;
}
