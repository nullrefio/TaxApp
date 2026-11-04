import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ParsedW2 } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { autoSpy } from '@shared/utilities/test.utilities';
import { W2ImportService } from './w2-import.service';

const parsed: ParsedW2 = {
  taxYear: 2026,
  employee: { firstName: 'Avery', lastName: 'Alvarez', ssn: '971114452', state: 'TX' },
  employer: { name: 'Lone Star Medical Center' },
  box1Wages: 1000,
  box2FederalTaxWithheld: 100,
  box3SocialSecurityWages: 1000,
  box4SocialSecurityTaxWithheld: 62,
  box5MedicareWages: 1000,
  box6MedicareTaxWithheld: 14.5,
  box7SocialSecurityTips: 0,
  box8AllocatedTips: 0,
  box10DependentCareBenefits: 0,
  box12Entries: [],
  isStatutoryEmployee: false,
  hasRetirementPlan: false,
  hasThirdPartySickPay: false,
  warnings: [],
};

describe('W2ImportService', () => {
  let api: ReturnType<typeof autoSpy<TaxApiService>>;
  let service: W2ImportService;

  beforeEach(() => {
    api = autoSpy(TaxApiService);
    api.createTaxReturn.mockReturnValue(of({ taxReturnId: 'r1' }));
    api.updateTaxReturn.mockReturnValue(of({}));
    api.updateFilers.mockReturnValue(of({ items: [] }));
    api.createW2.mockReturnValue(of({}));
    api.deleteTaxReturn.mockReturnValue(of(undefined));
    TestBed.configureTestingModule({ providers: [{ provide: TaxApiService, useValue: api }] });
    service = TestBed.inject(W2ImportService);
  });

  it('creates the return, then the filing status, filers and a W-2 per person', async () => {
    const spouse = { ...parsed, employee: { ...parsed.employee, firstName: 'Morgan' } };
    const id = await service.createReturn(2026, 'MarriedFilingJointly', [
      { role: 'Primary', parsed, dateOfBirth: '1985-06-01' },
      { role: 'Spouse', parsed: spouse, dateOfBirth: '1986-07-02' },
    ]);

    expect(id).toBe('r1');
    expect(api.createTaxReturn).toHaveBeenCalledWith(2026);
    expect(api.updateTaxReturn).toHaveBeenCalledWith('r1', expect.objectContaining({ filingStatus: 'MarriedFilingJointly' }));
    const filers = api.updateFilers.mock.calls[0][1];
    expect(filers.map((f: { role: string }) => f.role)).toEqual(['Primary', 'Spouse']);
    expect(api.createW2).toHaveBeenCalledTimes(2);
    expect(api.deleteTaxReturn).not.toHaveBeenCalled();
  });

  it('deletes the half-built return when a later step fails, and rethrows the original error', async () => {
    const problem = { status: 422, messages: ['Box 12 code not allowed.'], fields: {} };
    api.createW2.mockReturnValue(throwError(() => problem));

    await expect(
      service.createReturn(2026, 'Single', [{ role: 'Primary', parsed, dateOfBirth: '1985-06-01' }]),
    ).rejects.toBe(problem);
    expect(api.deleteTaxReturn).toHaveBeenCalledWith('r1');
  });

  it('does not delete anything when the year already has a return', async () => {
    const conflict = { status: 409, messages: ['You already have a 2026 return.'], fields: {} };
    api.createTaxReturn.mockReturnValue(throwError(() => conflict));

    await expect(
      service.createReturn(2026, 'Single', [{ role: 'Primary', parsed, dateOfBirth: '1985-06-01' }]),
    ).rejects.toBe(conflict);
    expect(api.deleteTaxReturn).not.toHaveBeenCalled();
    expect(api.updateTaxReturn).not.toHaveBeenCalled();
  });
});
