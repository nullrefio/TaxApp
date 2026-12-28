import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { TaxApiService } from '@core/api/tax-api.service';
import { BrowserSession } from '@core/browser-session/browser-session.service';
import { QuizSession } from '@core/quiz/quiz-session.service';
import { QuizClaim } from '@app/store/quiz-claim.service';
import { autoSpy } from '@shared/utilities/test.utilities';
import { StartPage } from './start.page';

describe('StartPage', () => {
  let api: ReturnType<typeof autoSpy<TaxApiService>>;
  let session: { claim: ReturnType<typeof vi.fn>; handoff: ReturnType<typeof signal> };
  let complete: ReturnType<typeof signal<boolean>>;
  let quiz: { isComplete: ReturnType<typeof signal<boolean>>; reset: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    api = autoSpy(TaxApiService);
    api.getTaxReturns.mockReturnValue(of({ items: [] }));
    session = { claim: vi.fn().mockResolvedValue(undefined), handoff: signal([]) };
    complete = signal(true);
    quiz = { isComplete: complete, reset: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: TaxApiService, useValue: api },
        { provide: BrowserSession, useValue: session },
        { provide: QuizSession, useValue: quiz },
        { provide: QuizClaim, useValue: autoSpy(QuizClaim) },
      ],
    });
  });

  async function create() {
    const fixture = TestBed.createComponent(StartPage);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('moves the checked W-2s to the account and offers to use them', async () => {
    session.claim.mockImplementation(async () => session.handoff.set([{}, {}]));

    const text = (await create()).textContent;

    expect(session.claim).toHaveBeenCalledTimes(1);
    expect(text).toContain('Use the 2 W-2s I already checked');
  });

  it('offers a single W-2 in the singular', async () => {
    session.claim.mockImplementation(async () => session.handoff.set([{}]));

    expect((await create()).textContent).toContain('Use the W-2 I already checked');
  });

  it('sends people with no finished quiz to their returns', async () => {
    complete.set(false);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    await create();

    expect(navigate).toHaveBeenCalledWith(['/returns']);
    expect(api.getTaxReturns).not.toHaveBeenCalled();
  });
});
