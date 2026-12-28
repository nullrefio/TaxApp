import { ParsedW2, SessionW2Write } from '@core/api/api.types';

/** One Box 12 line as the person types it. */
export interface Box12Line {
  code: string;
  amount: string;
}

/**
 * A W-2 as text boxes. Every number is a string while the person edits it. There is no Social Security number in
 * here on purpose: the replica page shows stars and nothing is ever read from or sent for that box.
 */
export interface W2Values {
  taxYear: string;
  firstName: string;
  middleInitial: string;
  lastName: string;
  addressLine1: string;
  city: string;
  state: string;
  postalCode: string;
  employerName: string;
  ein: string;
  employerAddress: string;
  employerCityStateZip: string;
  box1: string;
  box2: string;
  box3: string;
  box4: string;
  box5: string;
  box6: string;
  box7: string;
  box8: string;
  box10: string;
  box12: Box12Line[];
  isStatutoryEmployee: boolean;
  hasRetirementPlan: boolean;
  hasThirdPartySickPay: boolean;
}

export const box12Rows = 4;

export function blankW2Values(): W2Values {
  return {
    taxYear: '2025',
    firstName: '',
    middleInitial: '',
    lastName: '',
    addressLine1: '',
    city: '',
    state: '',
    postalCode: '',
    employerName: '',
    ein: '',
    employerAddress: '',
    employerCityStateZip: '',
    box1: '',
    box2: '',
    box3: '',
    box4: '',
    box5: '',
    box6: '',
    box7: '',
    box8: '',
    box10: '',
    box12: Array.from({ length: box12Rows }, () => ({ code: '', amount: '' })),
    isStatutoryEmployee: false,
    hasRetirementPlan: false,
    hasThirdPartySickPay: false,
  };
}

const text = (value: string | null | undefined): string => value ?? '';
const money = (value: number | null | undefined): string =>
  value == null || value === 0 ? '' : String(value);

function box12Lines(entries: { code: string; amount: number }[]): Box12Line[] {
  const lines = entries
    .slice(0, box12Rows)
    .map((e) => ({ code: e.code, amount: String(e.amount) }));
  while (lines.length < box12Rows) lines.push({ code: '', amount: '' });
  return lines;
}

/** What was read from the PDF, as boxes to check. The Social Security number is ignored even if it were present. */
export function valuesFromParsed(parsed: ParsedW2): W2Values {
  return {
    taxYear: parsed.taxYear == null ? '' : String(parsed.taxYear),
    firstName: parsed.employee.firstName,
    middleInitial: text(parsed.employee.middleInitial),
    lastName: parsed.employee.lastName,
    addressLine1: text(parsed.employee.addressLine1),
    city: text(parsed.employee.city),
    state: text(parsed.employee.state),
    postalCode: text(parsed.employee.postalCode),
    employerName: parsed.employer.name,
    ein: text(parsed.employer.ein),
    employerAddress: text(parsed.employer.addressLine1),
    employerCityStateZip: text(parsed.employer.cityStateZip),
    box1: money(parsed.box1Wages),
    box2: money(parsed.box2FederalTaxWithheld),
    box3: money(parsed.box3SocialSecurityWages),
    box4: money(parsed.box4SocialSecurityTaxWithheld),
    box5: money(parsed.box5MedicareWages),
    box6: money(parsed.box6MedicareTaxWithheld),
    box7: money(parsed.box7SocialSecurityTips),
    box8: money(parsed.box8AllocatedTips),
    box10: money(parsed.box10DependentCareBenefits),
    box12: box12Lines(parsed.box12Entries),
    isStatutoryEmployee: parsed.isStatutoryEmployee,
    hasRetirementPlan: parsed.hasRetirementPlan,
    hasThirdPartySickPay: parsed.hasThirdPartySickPay,
  };
}

export function valuesFromSession(w2: SessionW2Write): W2Values {
  return {
    taxYear: w2.taxYear == null ? '' : String(w2.taxYear),
    firstName: w2.employeeFirstName,
    middleInitial: text(w2.employeeMiddleInitial),
    lastName: w2.employeeLastName,
    addressLine1: text(w2.employeeAddressLine1),
    city: text(w2.employeeCity),
    state: text(w2.employeeState),
    postalCode: text(w2.employeePostalCode),
    employerName: w2.employerName,
    ein: text(w2.employerEin),
    employerAddress: text(w2.employerAddressLine1),
    employerCityStateZip: text(w2.employerCityStateZip),
    box1: money(w2.box1Wages),
    box2: money(w2.box2FederalTaxWithheld),
    box3: money(w2.box3SocialSecurityWages),
    box4: money(w2.box4SocialSecurityTaxWithheld),
    box5: money(w2.box5MedicareWages),
    box6: money(w2.box6MedicareTaxWithheld),
    box7: money(w2.box7SocialSecurityTips),
    box8: money(w2.box8AllocatedTips),
    box10: money(w2.box10DependentCareBenefits),
    box12: box12Lines(w2.box12Entries),
    isStatutoryEmployee: w2.isStatutoryEmployee,
    hasRetirementPlan: w2.hasRetirementPlan,
    hasThirdPartySickPay: w2.hasThirdPartySickPay,
  };
}

/** "$52,000.50" and "52000.5" both read as 52000.5. Empty is null. Anything else that is not a number is NaN. */
export function parseMoney(value: string): number | null {
  const cleaned = value.replace(/[$,\s]/g, '');
  if (cleaned === '') return null;
  return /^\d+(\.\d{1,2})?$/.test(cleaned) ? Number(cleaned) : Number.NaN;
}

const orNull = (value: string): string | null => {
  const trimmed = value.trim();
  return trimmed === '' ? null : trimmed;
};

/** What is wrong with the boxes, in plain words, in the order the form reads. Empty means it can be saved. */
export function problemsInValues(v: W2Values): string[] {
  const problems: string[] = [];
  if (v.firstName.trim() === '' || v.lastName.trim() === '')
    problems.push('Enter your first and last name.');
  if (v.employerName.trim() === '') problems.push("Enter your employer's name.");

  const moneyBoxes: [string, string][] = [
    ['Box 1', v.box1],
    ['Box 2', v.box2],
    ['Box 3', v.box3],
    ['Box 4', v.box4],
    ['Box 5', v.box5],
    ['Box 6', v.box6],
    ['Box 7', v.box7],
    ['Box 8', v.box8],
    ['Box 10', v.box10],
    ...v.box12.map((l, i): [string, string] => [`Box 12 line ${i + 1}`, l.amount]),
  ];
  for (const [label, value] of moneyBoxes)
    if (Number.isNaN(parseMoney(value)))
      problems.push(`${label} must be a dollar amount, like 52000.50.`);

  if (parseMoney(v.box1) == null) problems.push('Enter the wages from Box 1.');
  for (const [i, line] of v.box12.entries())
    if (line.amount.trim() !== '' && line.code.trim() === '')
      problems.push(`Box 12 line ${i + 1} needs a code, like D.`);

  const year = v.taxYear.trim();
  if (year !== '' && !/^\d{4}$/.test(year))
    problems.push('The tax year must be 4 numbers, like 2025.');
  if (v.state.trim() !== '' && !/^[A-Za-z]{2}$/.test(v.state.trim()))
    problems.push('The state must be 2 letters, like TX.');
  return problems;
}

/** The boxes as the server stores them. Only call when `problemsInValues` is empty. */
export function toSessionW2(v: W2Values): SessionW2Write {
  const num = (value: string): number => parseMoney(value) ?? 0;
  const year = v.taxYear.trim();
  return {
    taxYear: year === '' ? null : Number(year),
    employeeFirstName: v.firstName.trim(),
    employeeMiddleInitial: orNull(v.middleInitial),
    employeeLastName: v.lastName.trim(),
    employeeAddressLine1: orNull(v.addressLine1),
    employeeCity: orNull(v.city),
    employeeState: orNull(v.state)?.toUpperCase() ?? null,
    employeePostalCode: orNull(v.postalCode),
    employerName: v.employerName.trim(),
    employerEin: orNull(v.ein),
    employerAddressLine1: orNull(v.employerAddress),
    employerCityStateZip: orNull(v.employerCityStateZip),
    box1Wages: parseMoney(v.box1),
    box2FederalTaxWithheld: parseMoney(v.box2),
    box3SocialSecurityWages: parseMoney(v.box3),
    box4SocialSecurityTaxWithheld: parseMoney(v.box4),
    box5MedicareWages: parseMoney(v.box5),
    box6MedicareTaxWithheld: parseMoney(v.box6),
    box7SocialSecurityTips: num(v.box7),
    box8AllocatedTips: num(v.box8),
    box10DependentCareBenefits: num(v.box10),
    box12Entries: v.box12
      .filter((l) => l.code.trim() !== '' && parseMoney(l.amount) != null)
      .map((l) => ({ code: l.code.trim().toUpperCase(), amount: num(l.amount) })),
    isStatutoryEmployee: v.isStatutoryEmployee,
    hasRetirementPlan: v.hasRetirementPlan,
    hasThirdPartySickPay: v.hasThirdPartySickPay,
  };
}

/** A saved W-2 in the shape the import page already understands. The Social Security number is always null. */
export function parsedFromSession(w2: SessionW2Write): ParsedW2 {
  return {
    taxYear: w2.taxYear ?? null,
    employee: {
      firstName: w2.employeeFirstName,
      middleInitial: w2.employeeMiddleInitial ?? null,
      lastName: w2.employeeLastName,
      ssn: null,
      ssnLast4: null,
      addressLine1: w2.employeeAddressLine1 ?? null,
      city: w2.employeeCity ?? null,
      state: w2.employeeState ?? null,
      postalCode: w2.employeePostalCode ?? null,
    },
    employer: {
      name: w2.employerName,
      ein: w2.employerEin ?? null,
      addressLine1: w2.employerAddressLine1 ?? null,
      cityStateZip: w2.employerCityStateZip ?? null,
    },
    box1Wages: w2.box1Wages ?? null,
    box2FederalTaxWithheld: w2.box2FederalTaxWithheld ?? null,
    box3SocialSecurityWages: w2.box3SocialSecurityWages ?? null,
    box4SocialSecurityTaxWithheld: w2.box4SocialSecurityTaxWithheld ?? null,
    box5MedicareWages: w2.box5MedicareWages ?? null,
    box6MedicareTaxWithheld: w2.box6MedicareTaxWithheld ?? null,
    box7SocialSecurityTips: w2.box7SocialSecurityTips,
    box8AllocatedTips: w2.box8AllocatedTips,
    box10DependentCareBenefits: w2.box10DependentCareBenefits,
    box12Entries: w2.box12Entries,
    isStatutoryEmployee: w2.isStatutoryEmployee,
    hasRetirementPlan: w2.hasRetirementPlan,
    hasThirdPartySickPay: w2.hasThirdPartySickPay,
    warnings: [],
  };
}
