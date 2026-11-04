import { IncomeDocument, IncomeDocumentFields, IncomeDocumentKind } from '@core/api/api.types';
import { formatDollars } from '@shared/utilities/money';

type Checked = Pick<
  IncomeDocumentFields,
  | 'section199ADividends'
  | 'foreignTaxPaid'
  | 'ordinaryDividends'
  | 'qualifiedDividends'
  | 'includesPriorYearLumpSum'
  | 'netBenefits'
  | 'grossDistribution'
  | 'taxableAmount'
  | 'basisReportedToIrs'
  | 'hasAdjustments'
>;

/** Inline stops and slips for one income document. The API repeats the stops on save; these show the reason sooner. */
export function checkIncomeDocument(kind: IncomeDocumentKind, v: Checked): string[] {
  const messages: string[] = [];
  if (kind === 'Dividends') {
    if (v.section199ADividends > 0)
      messages.push('Box 5 (Section 199A dividends) needs Form 8995, which this wizard does not handle.');
    if (v.foreignTaxPaid > 0)
      messages.push('Box 7 (foreign tax paid) needs the foreign tax credit, which this wizard does not handle.');
    if (v.qualifiedDividends > v.ordinaryDividends)
      messages.push('Box 1b (qualified dividends) cannot be more than box 1a (ordinary dividends).');
  }
  if (kind === 'SocialSecurity') {
    if (v.includesPriorYearLumpSum)
      messages.push('A lump-sum payment for an earlier year needs a special election this wizard does not handle.');
    if (v.netBenefits <= 0) messages.push('Enter the net benefits from box 5.');
  }
  if (kind === 'Sale') {
    if (!v.basisReportedToIrs)
      messages.push('A sale whose basis was not reported to the IRS (box 12 not checked) needs Form 8949, which this wizard does not prepare.');
    if (v.hasAdjustments)
      messages.push('A wash sale or other adjustment needs Form 8949, which this wizard does not prepare.');
  }
  if (kind === 'Retirement' && v.taxableAmount > v.grossDistribution)
    messages.push('Box 2a (taxable amount) cannot be more than box 1 (gross distribution).');
  return messages;
}

/** One line describing what a saved document contributes. */
export function summarize(doc: IncomeDocument): string {
  switch (doc.kind) {
    case 'Interest':
      return `interest ${formatDollars(doc.taxableInterest)}`;
    case 'Dividends':
      return `dividends ${formatDollars(doc.ordinaryDividends)}, capital gain distributions ${formatDollars(doc.capitalGainDistributions)}`;
    case 'SocialSecurity':
      return `net benefits ${formatDollars(doc.netBenefits)}`;
    case 'Retirement':
      return `${doc.isIra ? 'IRA' : 'pension'} distribution ${formatDollars(doc.grossDistribution)}, taxable ${formatDollars(doc.taxableAmount)}`;
    case 'Unemployment':
      return `unemployment ${formatDollars(doc.unemploymentAmount)}`;
    case 'Sale':
      return `${doc.isLongTerm ? 'long-term' : 'short-term'} sale ${formatDollars(doc.proceeds)}, cost ${formatDollars(doc.costBasis)}`;
  }
}
