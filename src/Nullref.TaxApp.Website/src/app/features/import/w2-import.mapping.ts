import {
  Box12Code,
  FilerRole,
  FilerWrite,
  FilingStatus,
  ParsedW2,
  UpdateTaxReturn,
  W2Fields,
} from '@core/api/api.types';
import { usStates } from '@shared/utilities/states';

/** Box 12 codes the wizard has an entry for. Anything else is for the person's records and is left out. */
const supportedBox12: readonly Box12Code[] = [
  'A', 'B', 'M', 'N', 'W', 'TP', 'TT', 'C', 'D', 'E', 'F', 'G', 'S', 'J', 'P', 'V', 'Y', 'AA', 'BB', 'DD', 'EE',
];

/** Codes that stop the wizard because the return would need a form this site cannot prepare (Form 8889, Schedule 2). */
const blockingBox12: readonly string[] = ['A', 'B', 'M', 'N'];

const isSupportedCode = (code: string): code is Box12Code =>
  (supportedBox12 as readonly string[]).includes(code);

/** What the W-2 did not give us, in words a person would use. Empty when the import can go ahead. */
export function missingFromW2(parsed: ParsedW2): string[] {
  const missing: string[] = [];
  if (!parsed.employer.name) missing.push('the employer name');
  if (!parsed.employee.firstName || !parsed.employee.lastName) missing.push('your name');
  const boxes: [string, number | null | undefined][] = [
    ['box 1 (wages)', parsed.box1Wages],
    ['box 2 (federal tax withheld)', parsed.box2FederalTaxWithheld],
    ['box 3 (Social Security wages)', parsed.box3SocialSecurityWages],
    ['box 4 (Social Security tax)', parsed.box4SocialSecurityTaxWithheld],
    ['box 5 (Medicare wages)', parsed.box5MedicareWages],
    ['box 6 (Medicare tax)', parsed.box6MedicareTaxWithheld],
  ];
  for (const [name, value] of boxes) if (value === null || value === undefined) missing.push(name);
  return missing;
}

/** Reasons this W-2 cannot become a return here, known before anything is saved. */
export function blockersInW2(parsed: ParsedW2): string[] {
  const blockers: string[] = [];
  for (const entry of parsed.box12Entries)
    if (blockingBox12.includes(entry.code))
      blockers.push(
        `Box 12 code ${entry.code} needs a form this site cannot prepare yet, so we cannot file this return.`,
      );
  if (parsed.isStatutoryEmployee)
    blockers.push('Box 13 "Statutory employee" is ticked, which this site cannot file yet.');
  if (parsed.box8AllocatedTips > 0)
    blockers.push('Box 8 (allocated tips) has an amount, which this site cannot file yet.');
  if (parsed.box10DependentCareBenefits > 0)
    blockers.push('Box 10 (dependent care benefits) has an amount, which this site cannot file yet.');
  return blockers;
}

/** Box 12 lines that are not carried into the return, for a note to the person. */
export function leftOutBox12(parsed: ParsedW2): string[] {
  return parsed.box12Entries.filter((e) => !isSupportedCode(e.code)).map((e) => e.code);
}

export function toW2Fields(parsed: ParsedW2, role: FilerRole): W2Fields {
  return {
    filerRole: role,
    employerName: parsed.employer.name,
    employerEin: parsed.employer.ein ?? null,
    box1Wages: parsed.box1Wages ?? 0,
    box2FederalTaxWithheld: parsed.box2FederalTaxWithheld ?? 0,
    box3SocialSecurityWages: parsed.box3SocialSecurityWages ?? 0,
    box4SocialSecurityTaxWithheld: parsed.box4SocialSecurityTaxWithheld ?? 0,
    box5MedicareWages: parsed.box5MedicareWages ?? 0,
    box6MedicareTaxWithheld: parsed.box6MedicareTaxWithheld ?? 0,
    box7SocialSecurityTips: parsed.box7SocialSecurityTips,
    box8AllocatedTips: parsed.box8AllocatedTips,
    box10DependentCareBenefits: parsed.box10DependentCareBenefits,
    isStatutoryEmployee: parsed.isStatutoryEmployee,
    isRetirementPlan: parsed.hasRetirementPlan,
    box14bOccupationCode: null,
    box12Entries: parsed.box12Entries
      .filter((e) => isSupportedCode(e.code))
      .map((e) => ({ code: e.code as Box12Code, amount: e.amount })),
  };
}

export function toFilerWrite(parsed: ParsedW2, role: FilerRole, dateOfBirth: string): FilerWrite {
  return {
    role,
    firstName: parsed.employee.firstName,
    lastName: parsed.employee.lastName,
    dateOfBirth,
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
    occupation: null,
    // The SSN stays null when the W-2 masks it; the print step asks for it then.
    ssn: parsed.employee.ssn ?? null,
  };
}

/** The filing status, plus the address printed on the W-2 (the print step lets the person correct it). */
export function toUpdateReturn(parsed: ParsedW2, filingStatus: FilingStatus): UpdateTaxReturn {
  const state = parsed.employee.state ?? '';
  return {
    filingStatus,
    charitableCashGifts: 0,
    estimatedPayments: 0,
    studentLoanInterest: 0,
    shortTermCapitalLossCarryover: 0,
    longTermCapitalLossCarryover: 0,
    addressLine1: parsed.employee.addressLine1 ?? null,
    addressLine2: null,
    city: parsed.employee.city ?? null,
    state: usStates.some((s) => s.code === state) ? state : 'Unknown',
    postalCode: parsed.employee.postalCode ?? null,
    routingNumber: null,
    accountNumber: null,
    clearBankInfo: false,
  };
}

/** True for a real calendar date in the past, written yyyy-MM-dd. */
export function isValidBirthDate(text: string, today = new Date()): boolean {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(text)) return false;
  const date = new Date(`${text}T00:00:00Z`);
  if (Number.isNaN(date.getTime()) || date.toISOString().slice(0, 10) !== text) return false;
  return date <= today && date.getUTCFullYear() >= 1900;
}
