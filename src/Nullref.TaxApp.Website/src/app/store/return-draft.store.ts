import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  ApiProblem,
  Calculation,
  Dependent,
  DependentWrite,
  EligibilityAnswers,
  EligibilityResult,
  Filer,
  FilerRole,
  FilerWrite,
  IncomeDocumentFields,
  HsaWrite,
  TaxReturn,
  TaxYear,
  UpdateTaxReturn,
  W2Fields,
} from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { WizardStep, firstUnfinishedStep, hasIncome, isStepOpen } from './wizard-steps';

/**
 * The open return, in signals. Components read this store and call its methods; only the store calls the API.
 * Each step saves when the filer presses Next. SSNs and bank numbers are write-only: they are sent once and the
 * store only ever holds the last four digits the API returns.
 */
@Injectable({ providedIn: 'root' })
export class ReturnDraftStore {
  private readonly api = inject(TaxApiService);

  readonly taxReturn = signal<TaxReturn | null>(null);
  readonly calculation = signal<Calculation | null>(null);
  readonly eligibility = signal<EligibilityResult | null>(null);
  /** The year's published figures (caps, status); shown on screens so they never drift from the engine's rules. */
  readonly rules = signal<TaxYear | null>(null);
  readonly eligibilityChecked = signal(false);
  readonly saving = signal(false);
  readonly problem = signal<ApiProblem | null>(null);

  /** The header estimate. Hidden until W-2s exist and while the saved calculation is out of date. */
  readonly estimate = computed(() => {
    const calculation = this.calculation();
    if (!calculation || calculation.isStale) return null;
    return calculation.refundAmount > 0
      ? { kind: 'refund' as const, amount: calculation.refundAmount }
      : { kind: 'owed' as const, amount: calculation.amountOwed };
  });

  readonly firstUnfinished = computed<WizardStep>(() => {
    const taxReturn = this.taxReturn();
    return taxReturn ? firstUnfinishedStep(taxReturn, this.eligibilityChecked()) : 'fit';
  });

  isOpen(step: WizardStep): boolean {
    const taxReturn = this.taxReturn();
    return taxReturn ? isStepOpen(step, taxReturn, this.eligibilityChecked()) : false;
  }

  async load(taxReturnId: string): Promise<void> {
    if (this.taxReturn()?.taxReturnId !== taxReturnId) {
      this.taxReturn.set(null);
      this.calculation.set(null);
      this.eligibility.set(null);
      this.eligibilityChecked.set(false);
    }
    this.problem.set(null);
    const loaded = await firstValueFrom(this.api.getTaxReturn(taxReturnId));
    this.taxReturn.set(loaded);
    if (loaded.isFitConfirmed) this.eligibilityChecked.set(true);
    if (this.rules()?.taxYear !== loaded.taxYear)
      this.rules.set(await firstValueFrom(this.api.getTaxYear(loaded.taxYear)));
    if (hasIncome(loaded)) await this.refreshCalculation(loaded.taxReturnId, false).catch(() => undefined);
  }

  clear(): void {
    this.taxReturn.set(null);
    this.calculation.set(null);
    this.eligibility.set(null);
    this.eligibilityChecked.set(false);
    this.problem.set(null);
  }

  async saveEligibility(answers: EligibilityAnswers): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      const result = await firstValueFrom(this.api.updateEligibility(current.taxReturnId, answers));
      this.eligibility.set(result);
      this.eligibilityChecked.set(result.isEligible);
      this.taxReturn.set({ ...current, eligibility: answers, isFitConfirmed: result.isEligible });
      return result.isEligible;
    });
  }

  /** Saves filing status, then filers, then dependents, in the order the API requires. */
  async saveHousehold(
    filingStatus: UpdateTaxReturn['filingStatus'],
    filers: FilerWrite[],
    dependents: DependentWrite[],
    spouseYearOfDeath: number | null = null,
  ): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      await firstValueFrom(
        this.api.updateTaxReturn(
          current.taxReturnId,
          this.toUpdate(current, { filingStatus, spouseYearOfDeath }),
        ),
      );
      await firstValueFrom(this.api.updateFilers(current.taxReturnId, filers));

      // Replace dependents: update by position, add extras, remove leftovers.
      const existing = current.dependents;
      for (let i = 0; i < dependents.length; i++) {
        if (i < existing.length)
          await firstValueFrom(
            this.api.updateDependent(current.taxReturnId, existing[i].dependentId, dependents[i]),
          );
        else await firstValueFrom(this.api.createDependent(current.taxReturnId, dependents[i]));
      }
      for (const extra of existing.slice(dependents.length))
        await firstValueFrom(this.api.deleteDependent(current.taxReturnId, extra.dependentId));

      await this.reload(current.taxReturnId);
      return true;
    });
  }

  async saveW2(w2Id: string | null, fields: W2Fields): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      if (w2Id) await firstValueFrom(this.api.updateW2(current.taxReturnId, w2Id, fields));
      else await firstValueFrom(this.api.createW2(current.taxReturnId, fields));
      await this.reload(current.taxReturnId);
      await this.recalculateAfterSave(current.taxReturnId);
      return true;
    });
  }

  async deleteW2(w2Id: string): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      await firstValueFrom(this.api.deleteW2(current.taxReturnId, w2Id));
      await this.reload(current.taxReturnId);
      if (hasIncome(this.taxReturn()!)) await this.recalculateAfterSave(current.taxReturnId);
      else this.calculation.set(null);
      return true;
    });
  }

  async saveIncomeDocument(documentId: string | null, fields: IncomeDocumentFields): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      if (documentId)
        await firstValueFrom(this.api.updateIncomeDocument(current.taxReturnId, documentId, fields));
      else await firstValueFrom(this.api.createIncomeDocument(current.taxReturnId, fields));
      await this.reload(current.taxReturnId);
      await this.recalculateAfterSave(current.taxReturnId);
      return true;
    });
  }

  async deleteIncomeDocument(documentId: string): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      await firstValueFrom(this.api.deleteIncomeDocument(current.taxReturnId, documentId));
      await this.reload(current.taxReturnId);
      if (hasIncome(this.taxReturn()!)) await this.recalculateAfterSave(current.taxReturnId);
      else this.calculation.set(null);
      return true;
    });
  }

  /** Saves HSA details per person (null removes a person's HSA). The filers are written together. */
  async saveHsa(hsaByRole: Partial<Record<FilerRole, HsaWrite | null>>): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      const filers: FilerWrite[] = current.filers.map((f) =>
        toFilerWrite(f, { hsa: f.role in hsaByRole ? (hsaByRole[f.role] ?? null) : (f.hsa ?? null) }),
      );
      await firstValueFrom(this.api.updateFilers(current.taxReturnId, filers));
      await this.reload(current.taxReturnId);
      await this.recalculateAfterSave(current.taxReturnId);
      return true;
    });
  }

  /** Saves IRA contributions and Saver's Credit distributions per person, then the student loan interest. */
  async saveSavings(
    byRole: Partial<Record<FilerRole, SavingsEntry>>,
    studentLoanInterest: number,
  ): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      const filers: FilerWrite[] = current.filers.map((f) => {
        const entry = byRole[f.role];
        return toFilerWrite(
          f,
          entry
            ? {
                traditionalIraContribution: entry.traditional,
                rothIraContribution: entry.roth,
                retirementDistributionsTestingPeriod: entry.distributions,
              }
            : {},
        );
      });
      await firstValueFrom(this.api.updateFilers(current.taxReturnId, filers));
      this.taxReturn.set(
        await firstValueFrom(
          this.api.updateTaxReturn(current.taxReturnId, this.toUpdate(current, { studentLoanInterest })),
        ),
      );
      await this.recalculateAfterSave(current.taxReturnId);
      return true;
    });
  }

  /** Saves education expenses per person and child care expenses per dependent. */
  async saveCredits(
    filerEducation: Partial<Record<FilerRole, EducationEntry>>,
    dependents: Record<string, EducationEntry & { care: number }>,
  ): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      const filers: FilerWrite[] = current.filers.map((f) => {
        const e = filerEducation[f.role];
        return toFilerWrite(
          f,
          e
            ? {
                educationExpenses: e.expenses,
                educationTaxFreeAssistance: e.assistance,
                educationClaimsAotc: e.claimsAotc,
              }
            : {},
        );
      });
      await firstValueFrom(this.api.updateFilers(current.taxReturnId, filers));
      for (const d of current.dependents) {
        const e = dependents[d.dependentId];
        if (!e) continue;
        await firstValueFrom(
          this.api.updateDependent(
            current.taxReturnId,
            d.dependentId,
            toDependentWrite(d, {
              educationExpenses: e.expenses,
              educationTaxFreeAssistance: e.assistance,
              educationClaimsAotc: e.claimsAotc,
              dependentCareExpenses: e.care,
            }),
          ),
        );
      }
      await this.reload(current.taxReturnId);
      await this.recalculateAfterSave(current.taxReturnId);
      return true;
    });
  }

  async saveExtras(
    charitableCashGifts: number,
    estimatedPayments = 0,
    shortTermCapitalLossCarryover = 0,
    longTermCapitalLossCarryover = 0,
  ): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      this.taxReturn.set(
        await firstValueFrom(
          this.api.updateTaxReturn(
            current.taxReturnId,
            this.toUpdate(current, {
              charitableCashGifts,
              estimatedPayments,
              shortTermCapitalLossCarryover,
              longTermCapitalLossCarryover,
            }),
          ),
        ),
      );
      await this.recalculateAfterSave(current.taxReturnId);
      return true;
    });
  }

  /** Saves the mailing address and optional direct deposit. Bank numbers are sent once and never held. */
  async savePrintDetails(details: {
    addressLine1: string;
    addressLine2: string;
    city: string;
    state: string;
    postalCode: string;
    routingNumber: string;
    accountNumber: string;
    clearBankInfo: boolean;
  }): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      this.taxReturn.set(
        await firstValueFrom(
          this.api.updateTaxReturn(current.taxReturnId, this.toUpdate(current, details)),
        ),
      );
      return true;
    });
  }

  /** Saves the SSNs the filer typed on the print step. Only filers and dependents with a typed value are sent. */
  async saveSsns(
    filerSsns: Record<string, string>,
    dependentSsns: Record<string, string>,
  ): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      const filers: FilerWrite[] = current.filers.map((f) =>
        toFilerWrite(f, { ssn: filerSsns[f.filerId] || null }),
      );
      await firstValueFrom(this.api.updateFilers(current.taxReturnId, filers));
      for (const d of current.dependents) {
        const ssn = dependentSsns[d.dependentId];
        if (!ssn) continue;
        await firstValueFrom(
          this.api.updateDependent(current.taxReturnId, d.dependentId, toDependentWrite(d, { ssn })),
        );
      }
      await this.reload(current.taxReturnId);
      return true;
    });
  }

  async calculate(): Promise<boolean> {
    const current = this.requireReturn();
    return this.run(async () => {
      await this.refreshCalculation(current.taxReturnId, true);
      return true;
    });
  }

  /** Builds the PDF packet; saving first so a stale calculation is never printed. */
  async buildPacket(): Promise<Blob | null> {
    const current = this.requireReturn();
    this.saving.set(true);
    this.problem.set(null);
    try {
      await this.refreshCalculation(current.taxReturnId, true);
      return await firstValueFrom(this.api.getForm(current.taxReturnId));
    } catch (error) {
      this.problem.set(error as ApiProblem);
      return null;
    } finally {
      this.saving.set(false);
    }
  }

  private toUpdate(current: TaxReturn, overrides: Partial<UpdateTaxReturn>): UpdateTaxReturn {
    return {
      filingStatus: current.filingStatus,
      charitableCashGifts: current.charitableCashGifts,
      estimatedPayments: current.estimatedPayments,
      studentLoanInterest: current.studentLoanInterest,
      shortTermCapitalLossCarryover: current.shortTermCapitalLossCarryover,
      longTermCapitalLossCarryover: current.longTermCapitalLossCarryover,
      spouseYearOfDeath: current.spouseYearOfDeath ?? null,
      addressLine1: current.addressLine1 ?? null,
      addressLine2: current.addressLine2 ?? null,
      city: current.city ?? null,
      state: current.state,
      postalCode: current.postalCode ?? null,
      routingNumber: null,
      accountNumber: null,
      clearBankInfo: false,
      ...overrides,
    };
  }

  private async reload(taxReturnId: string): Promise<void> {
    this.taxReturn.set(await firstValueFrom(this.api.getTaxReturn(taxReturnId)));
  }

  /**
   * The input is already saved when this runs, so a return that cannot be calculated yet must not look like a failed save
   * (the filer would save it again). The review step recalculates and shows why.
   */
  private async recalculateAfterSave(taxReturnId: string): Promise<void> {
    try {
      await this.refreshCalculation(taxReturnId, true);
    } catch {
      this.calculation.set(null);
    }
  }

  private async refreshCalculation(taxReturnId: string, create: boolean): Promise<void> {
    try {
      this.calculation.set(
        await firstValueFrom(
          create ? this.api.createCalculation(taxReturnId) : this.api.getCalculation(taxReturnId),
        ),
      );
    } catch (error) {
      // A 404 on read just means nothing has been calculated yet. A 422 on create is shown by the caller's step.
      if ((error as ApiProblem).status === 404 && !create) {
        this.calculation.set(null);
        return;
      }
      throw error;
    }
  }

  private requireReturn(): TaxReturn {
    const current = this.taxReturn();
    if (!current) throw new Error('No return is open.');
    return current;
  }

  private async run(work: () => Promise<boolean>): Promise<boolean> {
    this.saving.set(true);
    this.problem.set(null);
    try {
      return await work();
    } catch (error) {
      this.problem.set(error as ApiProblem);
      return false;
    } finally {
      this.saving.set(false);
    }
  }
}

export interface EducationEntry {
  expenses: number;
  assistance: number;
  claimsAotc: boolean;
}

export interface SavingsEntry {
  traditional: number;
  roth: number;
  distributions: number;
}

/** A saved filer as a write model; every field the person did not just change is carried over. */
function toFilerWrite(f: Filer, overrides: Partial<FilerWrite> = {}): FilerWrite {
  return {
    role: f.role,
    firstName: f.firstName,
    lastName: f.lastName,
    dateOfBirth: f.dateOfBirth,
    isBlind: f.isBlind,
    canBeClaimedAsDependent: f.canBeClaimedAsDependent,
    isEligibleEducator: f.isEligibleEducator,
    educatorExpenses: f.educatorExpenses,
    isFullTimeStudent: f.isFullTimeStudent,
    hasWorkValidSsn: f.hasWorkValidSsn,
    traditionalIraContribution: f.traditionalIraContribution,
    rothIraContribution: f.rothIraContribution,
    retirementDistributionsTestingPeriod: f.retirementDistributionsTestingPeriod,
    educationExpenses: f.educationExpenses,
    educationTaxFreeAssistance: f.educationTaxFreeAssistance,
    educationClaimsAotc: f.educationClaimsAotc,
    hsa: f.hsa ?? null,
    occupation: f.occupation ?? null,
    ssn: null,
    ...overrides,
  };
}

/** A saved dependent as a write model, carrying over every field the person did not just change. */
function toDependentWrite(d: Dependent, overrides: Partial<DependentWrite> = {}): DependentWrite {
  return {
    firstName: d.firstName,
    lastName: d.lastName,
    dateOfBirth: d.dateOfBirth,
    relationship: d.relationship,
    monthsLivedWithFiler: d.monthsLivedWithFiler,
    hasWorkValidSsn: d.hasWorkValidSsn,
    isFullTimeStudent: d.isFullTimeStudent,
    isPermanentlyDisabled: d.isPermanentlyDisabled,
    couldBeClaimedByOther: d.couldBeClaimedByOther,
    educationExpenses: d.educationExpenses,
    educationTaxFreeAssistance: d.educationTaxFreeAssistance,
    educationClaimsAotc: d.educationClaimsAotc,
    dependentCareExpenses: d.dependentCareExpenses,
    ssn: null,
    ...overrides,
  };
}
