import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { Calculation, TaxReturn } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { autoSpy } from '@shared/utilities/test.utilities';
import { ReturnDraftStore } from './return-draft.store';

const taxReturn = {
  taxReturnId: 'r1',
  taxYear: 2026,
  status: 'Draft',
  filingStatus: 'Single',
  filers: [],
  dependents: [],
  w2s: [],
  incomeDocuments: [],
  charitableCashGifts: 0,
  estimatedPayments: 0,
  studentLoanInterest: 0,
  shortTermCapitalLossCarryover: 0,
  longTermCapitalLossCarryover: 0,
  state: 'Unknown',
} as unknown as TaxReturn;
const calc = (over: Partial<Calculation>): Calculation => ({
  calculationId: 'c',
  calculatedTimestamp: '',
  rulesVersion: 'TaxYear2026',
  isStale: false,
  refundAmount: 0,
  amountOwed: 0,
  lines: [],
  ...over,
});

describe('ReturnDraftStore', () => {
  let api: ReturnType<typeof autoSpy<TaxApiService>>;
  let store: ReturnDraftStore;

  beforeEach(() => {
    api = autoSpy(TaxApiService);
    api.getTaxReturn.mockReturnValue(of(taxReturn));
    api.getTaxYear.mockReturnValue(of({ taxYear: 2026, isFinal: false } as never));
    TestBed.configureTestingModule({ providers: [{ provide: TaxApiService, useValue: api }] });
    store = TestBed.inject(ReturnDraftStore);
  });

  it('shows a refund estimate, an owed estimate, and nothing when stale', () => {
    store.calculation.set(calc({ refundAmount: 120 }));
    expect(store.estimate()).toEqual({ kind: 'refund', amount: 120 });
    store.calculation.set(calc({ amountOwed: 45 }));
    expect(store.estimate()).toEqual({ kind: 'owed', amount: 45 });
    store.calculation.set(calc({ refundAmount: 120, isStale: true }));
    expect(store.estimate()).toBeNull();
  });

  it('loads the return and its year rules', async () => {
    await store.load('r1');
    expect(store.taxReturn()?.taxReturnId).toBe('r1');
    expect(store.rules()?.taxYear).toBe(2026);
  });

  it('keeps the API problem when a save fails and reports false', async () => {
    await store.load('r1');
    api.updateTaxReturn.mockReturnValue(
      throwError(() => ({ status: 422, messages: ['Choose a filing status.'], fields: {} })),
    );
    expect(await store.saveExtras(10)).toBe(false);
    expect(store.problem()?.messages).toEqual(['Choose a filing status.']);
    expect(store.saving()).toBe(false);
  });

  it('sends only typed SSNs and never keeps them', async () => {
    await store.load('r1');
    store.taxReturn.set({
      ...taxReturn,
      filers: [
        {
          filerId: 'f1',
          role: 'Primary',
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
        },
      ],
      dependents: [],
    });
    api.updateFilers.mockReturnValue(of({ items: [] }));
    await store.saveSsns({ f1: '123456789' }, {});
    expect(api.updateFilers).toHaveBeenCalledWith('r1', [
      expect.objectContaining({ ssn: '123456789' }),
    ]);
    expect(JSON.stringify(store.taxReturn())).not.toContain('123456789');
  });
});
