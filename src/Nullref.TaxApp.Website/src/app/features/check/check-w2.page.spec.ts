import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { BrowserSession } from '@core/browser-session/browser-session.service';
import { W2PhotoReader } from '@core/ocr/w2-photo-reader.service';
import { QuizSession } from '@core/quiz/quiz-session.service';
import { autoSpy } from '@shared/utilities/test.utilities';
import { CheckW2Page } from './check-w2.page';

describe('CheckW2Page', () => {
  let session: ReturnType<typeof autoSpy<BrowserSession>> & { w2List: ReturnType<typeof signal> };
  let photos: ReturnType<typeof autoSpy<W2PhotoReader>>;
  let complete: ReturnType<typeof signal<boolean>>;

  beforeEach(() => {
    complete = signal(true);
    session = Object.assign(autoSpy(BrowserSession), { w2List: signal([]) });
    session.load.mockResolvedValue(undefined);
    photos = autoSpy(W2PhotoReader);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: BrowserSession, useValue: session },
        { provide: W2PhotoReader, useValue: photos },
        { provide: QuizSession, useValue: { isComplete: complete } },
      ],
    });
  });

  async function create() {
    const fixture = TestBed.createComponent(CheckW2Page);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  async function choose(fixture: Awaited<ReturnType<typeof create>>, file: File) {
    const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>(
      'input[type=file]',
    )!;
    Object.defineProperty(input, 'files', { value: [file], configurable: true });
    input.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('sends people who have not done the quiz back to it', async () => {
    complete.set(false);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    await create();

    expect(navigate).toHaveBeenCalledWith(['/check']);
    expect(session.load).not.toHaveBeenCalled();
  });

  it('says the Social Security number is never read and that photos stay on the phone', async () => {
    const text = ((await create()).nativeElement as HTMLElement).textContent;

    expect(text).toContain('We never read it from your W-2');
    expect(text).toContain('never sent to us');
  });

  it('reads a photo on the phone and fills the replica without calling the server', async () => {
    photos.read.mockResolvedValue({
      values: { box1: '52000.50' },
      boxesFound: 1,
      notes: ['Check every box.'],
    });
    const fixture = await create();

    const element = await choose(fixture, new File(['x'], 'w2.jpg', { type: 'image/jpeg' }));

    expect(photos.read).toHaveBeenCalledTimes(1);
    expect(session.readW2).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Check your W-2');
    expect(element.textContent).toContain('Check every box.');
    expect(element.querySelector<HTMLInputElement>('#w2-box1')!.value).toBe('52000.50');
  });

  it('sends a PDF to the server reader', async () => {
    session.readW2.mockResolvedValue({
      taxYear: 2025,
      employee: { firstName: 'Avery', lastName: 'Alvarez' },
      employer: { name: 'Acme' },
      box1Wages: 100,
      box12Entries: [],
      warnings: [],
    });
    const fixture = await create();

    const element = await choose(
      fixture,
      new File(['%PDF'], 'w2.pdf', { type: 'application/pdf' }),
    );

    expect(session.readW2).toHaveBeenCalledTimes(1);
    expect(photos.read).not.toHaveBeenCalled();
    expect(element.textContent).toContain('Check your W-2');
  });

  it('refuses a file that is neither a PDF nor a photo', async () => {
    const element = await choose(
      await create(),
      new File(['x'], 'w2.docx', { type: 'text/plain' }),
    );

    expect(element.textContent).toContain('not a PDF or a photo');
    expect(photos.read).not.toHaveBeenCalled();
    expect(session.readW2).not.toHaveBeenCalled();
  });

  it('lets the person type it when the photo cannot be read', async () => {
    photos.read.mockRejectedValue(new Error('boom'));
    const element = await choose(await create(), new File(['x'], 'w2.png', { type: 'image/png' }));

    expect(element.textContent).toContain('We could not read that file');
    expect(element.textContent).not.toContain('Check your W-2');
  });
});
