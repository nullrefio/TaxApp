import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { SessionW2 } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { BrowserSession } from '@core/browser-session/browser-session.service';
import { QuizSession } from '@core/quiz/quiz-session.service';
import { QuizClaim } from '@app/store/quiz-claim.service';
import { autoSpy } from '@shared/utilities/test.utilities';
import { W2ImportService } from './w2-import.service';
import { ImportW2Page } from './import-w2.page';

const kept: SessionW2 = {
  browserSessionW2Id: 'w1',
  taxYear: 2025,
  employeeFirstName: 'Avery',
  employeeLastName: 'Alvarez',
  employerName: 'Acme Co',
  box1Wages: 52000.5,
  box7SocialSecurityTips: 0,
  box8AllocatedTips: 0,
  box10DependentCareBenefits: 0,
  box12Entries: [],
  isStatutoryEmployee: false,
  hasRetirementPlan: false,
  hasThirdPartySickPay: false,
};

describe('ImportW2Page', () => {
  let session: { takeHandoff: ReturnType<typeof vi.fn> };
  let api: ReturnType<typeof autoSpy<TaxApiService>>;

  beforeEach(() => {
    session = { takeHandoff: vi.fn().mockReturnValue([kept]) };
    api = autoSpy(TaxApiService);
    api.getTaxYear.mockReturnValue(of({ taxYear: 2025 }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: TaxApiService, useValue: api },
        { provide: BrowserSession, useValue: session },
        { provide: W2ImportService, useValue: autoSpy(W2ImportService) },
        { provide: QuizClaim, useValue: autoSpy(QuizClaim) },
        { provide: QuizSession, useValue: { isComplete: signal(true) } },
      ],
    });
  });

  it('fills the first slot with the W-2 checked before the account, without uploading it again', async () => {
    const fixture = TestBed.createComponent(ImportW2Page);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(session.takeHandoff).toHaveBeenCalledTimes(1);
    expect(text).toContain('The W-2 you checked');
    expect(text).toContain('Acme Co');
    expect(api.parseW2).not.toHaveBeenCalled();
  });

  it('never shows a Social Security number for a W-2 that was kept', async () => {
    const fixture = TestBed.createComponent(ImportW2Page);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).not.toMatch(/\d{3}-\d{2}-\d{4}/);
  });

  it('checks the tax year of the kept W-2 is supported', async () => {
    TestBed.createComponent(ImportW2Page);
    await Promise.resolve();

    expect(api.getTaxYear).toHaveBeenCalledWith(2025);
  });
});
