import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import {
  FilerRole,
  IncomeDocument,
  IncomeDocumentFields,
  IncomeDocumentKind,
  RetirementDistributionCode,
} from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { formatDollars } from '@shared/utilities/money';
import { YesNo } from '@shared/components/yes-no.component';
import { checkIncomeDocument, summarize } from './income-checks';

type MoneyField =
  | 'federalTaxWithheld'
  | 'taxableInterest'
  | 'taxExemptInterest'
  | 'earlyWithdrawalPenalty'
  | 'ordinaryDividends'
  | 'qualifiedDividends'
  | 'capitalGainDistributions'
  | 'section199ADividends'
  | 'foreignTaxPaid'
  | 'netBenefits'
  | 'grossDistribution'
  | 'taxableAmount'
  | 'unemploymentAmount'
  | 'proceeds'
  | 'costBasis';

interface KindConfig {
  kind: IncomeDocumentKind;
  title: string;
  form: string;
  help: string;
  fields: { name: MoneyField; label: string; hint?: string }[];
}

const kinds: KindConfig[] = [
  {
    kind: 'Interest',
    title: 'Bank and savings interest',
    form: 'Form 1099-INT',
    help: 'Add box 1 and box 3 (U.S. savings bond and Treasury interest) together. Interest on a bond used for college costs, box 9 and box 10 amounts are not handled here.',
    fields: [
      { name: 'taxableInterest', label: 'Box 1 and 3 Interest income' },
      { name: 'earlyWithdrawalPenalty', label: 'Box 2 Early withdrawal penalty' },
      { name: 'federalTaxWithheld', label: 'Box 4 Federal income tax withheld' },
      { name: 'taxExemptInterest', label: 'Box 8 Tax-exempt interest' },
    ],
  },
  {
    kind: 'Dividends',
    title: 'Dividends',
    form: 'Form 1099-DIV',
    help: 'Box 2a capital gain distributions are fine when you sold nothing else. Boxes 2b to 2f, 5 (REIT dividends), 7 (foreign tax) and 13 cannot be filed here: if they show an amount, use IRS Free File.',
    fields: [
      { name: 'ordinaryDividends', label: 'Box 1a Total ordinary dividends', hint: 'Box 1b is included in box 1a.' },
      { name: 'qualifiedDividends', label: 'Box 1b Qualified dividends' },
      { name: 'capitalGainDistributions', label: 'Box 2a Total capital gain distributions' },
      { name: 'federalTaxWithheld', label: 'Box 4 Federal income tax withheld' },
      { name: 'section199ADividends', label: 'Box 5 Section 199A dividends', hint: 'Must be 0 to file here.' },
      { name: 'foreignTaxPaid', label: 'Box 7 Foreign tax paid', hint: 'Must be 0 to file here.' },
    ],
  },
  {
    kind: 'SocialSecurity',
    title: 'Social Security benefits',
    form: 'Form SSA-1099',
    help: 'Enter box 5, the net benefits for the year. Only part of it may be taxable; the wizard works that out.',
    fields: [
      { name: 'netBenefits', label: 'Box 5 Net benefits' },
      { name: 'federalTaxWithheld', label: 'Box 6 Voluntary federal income tax withheld' },
    ],
  },
  {
    kind: 'Retirement',
    title: 'Pensions, annuities and IRA withdrawals',
    form: 'Form 1099-R',
    help: 'Box 2a must show a taxable amount. If box 2b "Taxable amount not determined" is checked, or you ever made nondeductible IRA contributions (Form 8606), this wizard cannot file your return.',
    fields: [
      { name: 'grossDistribution', label: 'Box 1 Gross distribution' },
      { name: 'taxableAmount', label: 'Box 2a Taxable amount' },
      { name: 'federalTaxWithheld', label: 'Box 4 Federal income tax withheld' },
    ],
  },
  {
    kind: 'Unemployment',
    title: 'Unemployment compensation',
    form: 'Form 1099-G',
    help: 'Box 2 state or local refunds are not entered here. They are not taxable if you took the standard deduction last year.',
    fields: [
      { name: 'unemploymentAmount', label: 'Box 1 Unemployment compensation' },
      { name: 'federalTaxWithheld', label: 'Box 4 Federal income tax withheld' },
    ],
  },
  {
    kind: 'Sale',
    title: 'Stock and fund sales',
    form: 'Form 1099-B',
    help: 'Enter one line per sale, or add up sales that are all short-term or all long-term. Only sales where the broker reported your cost (box 12 checked) and nothing was adjusted can be filed here.',
    fields: [
      { name: 'proceeds', label: 'Box 1d Proceeds' },
      { name: 'costBasis', label: 'Box 1e Cost or other basis' },
      { name: 'federalTaxWithheld', label: 'Box 4 Federal income tax withheld' },
    ],
  },
];

const codes: { value: RetirementDistributionCode; label: string }[] = [
  { value: 'Normal', label: '7 Normal distribution' },
  { value: 'Rollover', label: 'G Direct rollover (not taxable)' },
  { value: 'EarlyNoException', label: '1 Early distribution, no known exception (10% extra tax)' },
  { value: 'EarlyWithException', label: '2 Early distribution, exception applies' },
  { value: 'Disability', label: '3 Disability' },
  { value: 'Death', label: '4 Death' },
  { value: 'QualifiedRoth', label: 'Q Qualified Roth distribution (not taxable)' },
];

/** Interest, dividends, Social Security, pension and unemployment forms, one card per form type. */
@Component({
  selector: 'app-income-step',
  imports: [ReactiveFormsModule, StepActions, YesNo],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>Other money</h2>
      <app-yes-no
        id="otherq"
        question="Did you get money from anything besides your job?"
        help="Bank interest, Social Security, unemployment, a 401(k) payout, or selling stocks. Look for 1099 forms."
        [value]="other()"
        (answer)="other.set($event)"
      />
      @if (other()) {
      <p class="muted">Add each 1099 form you got, one at a time.</p>
      @for (config of kinds; track config.kind) {
        <div class="kind">
          <h3>{{ config.title }} <span class="muted">({{ config.form }})</span></h3>
          @for (doc of docsOf(config.kind); track doc.incomeDocumentId) {
            <div class="card row">
              <div>
                <strong>{{ doc.payerName }}</strong> ({{ nameOf(doc.filerRole) }}) — {{ summary(doc) }}
              </div>
              <div>
                <button type="button" (click)="edit(doc)">Edit</button>
                <button type="button" class="danger" (click)="remove(doc)">Delete</button>
              </div>
            </div>
          }
          @if (editingKind() !== config.kind) {
            <button type="button" (click)="startNew(config.kind)">Add a {{ config.form }}</button>
          }
          @if (editingKind() === config.kind) {
            <form class="card" [formGroup]="form" (ngSubmit)="save()">
              <h4>{{ editingId() ? 'Edit' : 'Add' }} {{ config.form }}</h4>
              <p class="muted">{{ config.help }}</p>
              @if (joint()) {
                <div class="field">
                  <label for="doc-role">Whose form is this?</label>
                  <select id="doc-role" formControlName="filerRole">
                    <option value="Primary">{{ nameOf('Primary') }}</option>
                    <option value="Spouse">{{ nameOf('Spouse') }}</option>
                  </select>
                </div>
              }
              <div class="field">
                <label for="doc-payer">Payer name</label>
                <input id="doc-payer" formControlName="payerName" />
              </div>
              @if (config.kind === 'Retirement') {
                <div class="field">
                  <label
                    ><input type="checkbox" role="switch" formControlName="isIra" /> The IRA/SEP/SIMPLE box is
                    checked</label
                  >
                </div>
                <div class="field">
                  <label for="doc-code">Box 7 Distribution code</label>
                  <select id="doc-code" formControlName="distributionCode">
                    @for (code of codes; track code.value) {
                      <option [value]="code.value">{{ code.label }}</option>
                    }
                  </select>
                  <span class="hint">Any other code cannot be filed here.</span>
                </div>
              }
              <div class="row">
                @for (field of config.fields; track field.name) {
                  <div class="field">
                    <label [for]="'doc-' + field.name">{{ field.label }}</label>
                    <input [id]="'doc-' + field.name" type="number" min="0" step="0.01" [formControlName]="field.name" />
                    @if (field.hint) {
                      <span class="hint">{{ field.hint }}</span>
                    }
                  </div>
                }
              </div>
              @if (config.kind === 'Sale') {
                <div class="field">
                  <label
                    ><input type="checkbox" role="switch" formControlName="isLongTerm" /> Held more than one
                    year (long-term)</label
                  >
                </div>
                <div class="field">
                  <label
                    ><input type="checkbox" role="switch" formControlName="basisReportedToIrs" /> The cost
                    (basis) was reported to the IRS (box 12 is checked)</label
                  >
                </div>
                <div class="field">
                  <label
                    ><input type="checkbox" role="switch" formControlName="hasAdjustments" /> There is a wash
                    sale (box 1g) or another adjustment</label
                  >
                </div>
              }
              @if (config.kind === 'SocialSecurity') {
                <div class="field">
                  <label
                    ><input type="checkbox" role="switch" formControlName="includesPriorYearLumpSum" /> This
                    includes a lump-sum payment for an earlier year</label
                  >
                </div>
              }
              @for (check of checks(); track check) {
                <div class="banner" role="alert">{{ check }}</div>
              }
              <div class="actions">
                <button type="button" (click)="cancel()">Cancel</button>
                <button class="primary" type="submit" [disabled]="form.invalid || checks().length > 0 || store.saving()">
                  Save
                </button>
              </div>
            </form>
          }
        </div>
      }
      }
    </section>
    <app-step-actions
      [back]="['../w2']"
      [disabled]="editingKind() !== null || store.saving() || !hasAny() || other() === null"
      (next)="next()"
    />
  `,
})
export class IncomeStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly kinds = kinds;
  protected readonly codes = codes;
  protected readonly money = formatDollars;
  protected readonly other = signal<boolean | null>(
    (this.store.taxReturn()?.incomeDocuments.length ?? 0) > 0 ? true : null,
  );
  protected readonly editingKind = signal<IncomeDocumentKind | null>(null);
  protected readonly editingId = signal<string | null>(null);

  protected readonly joint = computed(
    () => this.store.taxReturn()?.filingStatus === 'MarriedFilingJointly',
  );
  protected readonly hasAny = computed(() => {
    const taxReturn = this.store.taxReturn();
    return !!taxReturn && taxReturn.w2s.length + taxReturn.incomeDocuments.length > 0;
  });

  private amount(): FormControl<number> {
    return new FormControl(0, {
      nonNullable: true,
      validators: [Validators.required, Validators.min(0), Validators.max(100_000_000)],
    });
  }
  protected readonly form = this.fb.group({
    filerRole: ['Primary' as FilerRole],
    payerName: ['', Validators.required],
    federalTaxWithheld: this.amount(),
    taxableInterest: this.amount(),
    taxExemptInterest: this.amount(),
    earlyWithdrawalPenalty: this.amount(),
    ordinaryDividends: this.amount(),
    qualifiedDividends: this.amount(),
    capitalGainDistributions: this.amount(),
    section199ADividends: this.amount(),
    foreignTaxPaid: this.amount(),
    netBenefits: this.amount(),
    includesPriorYearLumpSum: false,
    isIra: false,
    grossDistribution: this.amount(),
    taxableAmount: this.amount(),
    distributionCode: ['Normal' as RetirementDistributionCode],
    unemploymentAmount: this.amount(),
    proceeds: this.amount(),
    costBasis: this.amount(),
    isLongTerm: false,
    basisReportedToIrs: true,
    hasAdjustments: false,
  });

  /** Re-evaluated after every form change through the form's own value. */
  protected checks(): string[] {
    const kind = this.editingKind();
    return kind ? checkIncomeDocument(kind, this.form.getRawValue()) : [];
  }

  protected docsOf(kind: IncomeDocumentKind): IncomeDocument[] {
    return (this.store.taxReturn()?.incomeDocuments ?? []).filter((d) => d.kind === kind);
  }

  protected summary(doc: IncomeDocument): string {
    return summarize(doc);
  }

  protected nameOf(role: FilerRole): string {
    const filer = this.store.taxReturn()?.filers.find((f) => f.role === role);
    return filer ? `${filer.firstName} ${filer.lastName}` : role;
  }

  protected startNew(kind: IncomeDocumentKind): void {
    this.form.reset();
    this.form.patchValue({ filerRole: 'Primary', distributionCode: 'Normal', basisReportedToIrs: true });
    this.editingId.set(null);
    this.editingKind.set(kind);
  }

  protected edit(doc: IncomeDocument): void {
    this.form.reset();
    this.form.patchValue({ ...doc });
    this.editingId.set(doc.incomeDocumentId);
    this.editingKind.set(doc.kind);
  }

  protected cancel(): void {
    this.editingKind.set(null);
  }

  protected async save(): Promise<void> {
    const kind = this.editingKind();
    if (!kind || this.form.invalid || this.checks().length > 0) return;
    const fields: IncomeDocumentFields = {
      ...this.form.getRawValue(),
      filerRole: this.joint() ? this.form.controls.filerRole.value : 'Primary',
      kind,
    };
    if (await this.store.saveIncomeDocument(this.editingId(), fields)) this.editingKind.set(null);
  }

  protected async remove(doc: IncomeDocument): Promise<void> {
    if (confirm(`Delete the form from ${doc.payerName}?`)) await this.store.deleteIncomeDocument(doc.incomeDocumentId);
  }

  protected next(): void {
    void this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'hsa']);
  }
}
