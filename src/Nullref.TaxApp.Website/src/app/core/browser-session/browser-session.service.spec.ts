import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { SessionW2, SessionW2Write } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { autoSpy } from '@shared/utilities/test.utilities';
import { BrowserSession } from './browser-session.service';

const w2: SessionW2Write = {
  employeeFirstName: 'Avery',
  employeeLastName: 'Alvarez',
  employerName: 'Acme',
  box1Wages: 52000,
  box7SocialSecurityTips: 0,
  box8AllocatedTips: 0,
  box10DependentCareBenefits: 0,
  box12Entries: [],
  isStatutoryEmployee: false,
  hasRetirementPlan: false,
  hasThirdPartySickPay: false,
};
const saved: SessionW2 = { ...w2, browserSessionW2Id: 'w1' };

describe('BrowserSession', () => {
  let api: ReturnType<typeof autoSpy<TaxApiService>>;
  let service: BrowserSession;

  beforeEach(() => {
    localStorage.clear();
    api = autoSpy(TaxApiService);
    api.startBrowserSession.mockReturnValue(
      of({ token: 't-1', expiresTimestamp: '2026-12-01T00:00:00' }),
    );
    api.createBrowserSessionW2.mockReturnValue(of(saved));
    api.deleteBrowserSessionW2.mockReturnValue(of(undefined));
    TestBed.configureTestingModule({ providers: [{ provide: TaxApiService, useValue: api }] });
    service = TestBed.inject(BrowserSession);
  });

  it('starts a session on first use and keeps the token in this browser', async () => {
    expect(service.hasToken()).toBe(false);

    await service.saveW2(w2);

    expect(api.startBrowserSession).toHaveBeenCalledTimes(1);
    expect(api.createBrowserSessionW2).toHaveBeenCalledWith('t-1', w2);
    expect(service.hasToken()).toBe(true);
    expect(service.w2List()).toEqual([saved]);
  });

  it('reuses the same session for later calls and can remove a W-2', async () => {
    const second: SessionW2 = { ...saved, browserSessionW2Id: 'w2' };
    api.createBrowserSessionW2.mockReturnValueOnce(of(saved)).mockReturnValueOnce(of(second));
    await service.saveW2(w2);
    await service.saveW2(w2);
    expect(api.startBrowserSession).toHaveBeenCalledTimes(1);

    await service.removeW2('w1');

    expect(api.deleteBrowserSessionW2).toHaveBeenCalledWith('t-1', 'w1');
    expect(service.w2List()).toEqual([second]);
  });

  it('never fails the person when saving the answers goes wrong', async () => {
    api.saveBrowserSessionAnswers.mockReturnValue(
      throwError(() => ({ status: 500, messages: [], fields: {} })),
    );

    await expect(service.saveAnswers({ hasW2: true }, 1)).resolves.toBeUndefined();
  });

  it('hands the W-2s to the account on claim and forgets the session', async () => {
    await service.saveW2(w2);
    api.claimBrowserSession.mockReturnValue(
      of({
        expiresTimestamp: '',
        isClaimed: true,
        answers: { yesNo: {}, jobCount: null },
        w2List: [saved],
      }),
    );

    await service.claim();

    expect(api.claimBrowserSession).toHaveBeenCalledWith('t-1');
    expect(service.hasToken()).toBe(false);
    expect(service.takeHandoff()).toEqual([saved]);
    expect(service.takeHandoff()).toEqual([]);
  });

  it('does nothing on claim when there is no session', async () => {
    await service.claim();

    expect(api.claimBrowserSession).not.toHaveBeenCalled();
    expect(service.takeHandoff()).toEqual([]);
  });

  it('forgets a session the server no longer knows', async () => {
    await service.saveW2(w2);
    api.getBrowserSession.mockReturnValue(
      throwError(() => ({ status: 404, messages: [], fields: {} })),
    );

    await service.load();

    expect(service.hasToken()).toBe(false);
    expect(service.w2List()).toEqual([]);
  });
});
