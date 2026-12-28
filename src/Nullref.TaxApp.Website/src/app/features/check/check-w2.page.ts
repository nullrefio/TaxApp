import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ApiProblem } from '@core/api/api.types';
import { BrowserSession } from '@core/browser-session/browser-session.service';
import { W2PhotoReader } from '@core/ocr/w2-photo-reader.service';
import { QuizSession } from '@core/quiz/quiz-session.service';
import { W2ReplicaComponent } from '@shared/w2/w2-replica.component';
import {
  W2Values,
  blankW2Values,
  problemsInValues,
  toSessionW2,
  valuesFromParsed,
} from '@shared/w2/w2-values';
import { formatDollars } from '@shared/utilities/money';

const maxBytes = 5_000_000;
const maxPhotoBytes = 25_000_000;
const maxW2 = 4;

/**
 * Before the account: add the W-2 you have. We read the PDF on our server, or a photo on the phone itself, show it as a
 * copy of the paper form with every box editable, and the person checks it. Only the checked values are saved (to a
 * temporary session, moved to the account later). The file is not kept and the Social Security number is never read,
 * shown or saved.
 */
@Component({
  selector: 'app-check-w2-page',
  imports: [RouterLink, W2ReplicaComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .wrap {
      max-width: 720px;
      margin: 0 auto;
      padding: 24px 16px 0;
    }
    h1 {
      font-size: clamp(1.8rem, 6vw, 2.4rem);
      line-height: 1.2;
      margin: 0 0 12px;
    }
    .help {
      font-size: 1.1rem;
      color: var(--color-text-muted);
      margin: 0 0 24px;
    }
    .choices {
      display: grid;
      gap: 12px;
      margin: 0 0 24px;
    }
    .choices .btn,
    .choices button,
    .big {
      min-height: 64px;
      font-size: 1.25rem;
      border-radius: 14px;
    }
    .drop {
      display: block;
      cursor: pointer;
      padding: 20px;
      text-align: center;
      border: 2px dashed var(--color-border);
      border-radius: 14px;
      background: var(--color-surface-alt);
      min-height: 64px;
      font-size: 1.25rem;
      box-sizing: border-box;
    }
    .drop:focus-within,
    .drop:hover {
      border-color: var(--color-primary);
    }
    .drop input {
      position: absolute;
      width: 1px;
      height: 1px;
      opacity: 0;
    }
    .saved {
      list-style: none;
      margin: 0 0 24px;
      padding: 0;
      display: grid;
      gap: 8px;
    }
    .saved li {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 12px;
      padding: 12px 16px;
      border: 1px solid var(--color-border);
      border-radius: 12px;
    }
    .secure {
      padding: 12px 16px;
      border-radius: 12px;
      background: var(--color-surface-alt);
      margin: 0 0 24px;
    }
    .problems {
      margin: 16px 0;
      padding-left: 20px;
    }
    .actions {
      display: grid;
      gap: 12px;
      margin: 24px 0;
    }
  `,
  template: `
    <main class="wrap">
      @switch (mode()) {
        @case ('list') {
          <h1>Add your W-2</h1>
          <p class="help">
            Upload a PDF or take a photo and we will fill in the boxes for you. You check them
            before anything is saved. A photo is read on your phone and is never sent to us.
          </p>
          <p class="secure">
            <strong>Your Social Security number stays private.</strong> We never read it from your
            W-2, never show it and never keep it. You type it yourself at the end, when you print.
          </p>

          @if (error()) {
            <div class="banner error" role="alert">{{ error() }}</div>
          }

          @if (saved().length > 0) {
            <h2>Your W-2s</h2>
            <ul class="saved">
              @for (w2 of saved(); track w2.browserSessionW2Id) {
                <li>
                  <span>
                    <strong>{{ w2.employerName }}</strong
                    ><br />
                    <span class="help">{{ wages(w2.box1Wages) }}</span>
                  </span>
                  <button type="button" (click)="remove(w2.browserSessionW2Id)" [disabled]="busy()">
                    Remove
                  </button>
                </li>
              }
            </ul>
          }

          @if (canAddMore()) {
            <div class="choices">
              <label class="drop">
                <input
                  type="file"
                  accept="application/pdf,.pdf,image/*"
                  [disabled]="busy()"
                  (change)="onFile($event)"
                />
                @if (busy()) {
                  Reading your W-2…{{ progress() > 0 ? ' ' + progress() + '%' : '' }}
                } @else {
                  {{ saved().length > 0 ? 'Add another W-2' : 'Upload or take a photo of my W-2' }}
                }
              </label>
              <button type="button" (click)="typeIt()" [disabled]="busy()">
                I will type it myself
              </button>
            </div>
          }

          <div class="actions">
            <a routerLink="/sign-up" class="btn primary big">
              {{ saved().length > 0 ? 'Next: make my free account' : 'Skip. Make my free account' }}
            </a>
            <a routerLink="/check/done">Back</a>
          </div>
        }
        @case ('check') {
          <h1>Check your W-2</h1>
          <p class="help">
            This looks like your paper W-2. Look at each box. Tap any box to fix it. When it all
            matches your W-2, tap "This is right".
          </p>
          @if (notes().length > 0) {
            @for (note of notes(); track note) {
              <div class="banner" role="status">{{ note }}</div>
            }
          }
          <app-w2-replica [(values)]="values" />
          @if (showProblems() && problems().length > 0) {
            <div class="banner error" role="alert">
              <strong>Fix these first:</strong>
              <ul class="problems">
                @for (p of problems(); track p) {
                  <li>{{ p }}</li>
                }
              </ul>
            </div>
          }
          @if (error()) {
            <div class="banner error" role="alert">{{ error() }}</div>
          }
          <div class="actions">
            <button type="button" class="primary big" [disabled]="busy()" (click)="save()">
              {{ busy() ? 'Saving…' : 'This is right' }}
            </button>
            <button type="button" (click)="cancel()" [disabled]="busy()">Cancel</button>
          </div>
        }
      }
    </main>
  `,
})
export class CheckW2Page implements OnInit {
  private readonly router = inject(Router);
  private readonly quiz = inject(QuizSession);
  private readonly session = inject(BrowserSession);
  private readonly photos = inject(W2PhotoReader);

  protected readonly mode = signal<'list' | 'check'>('list');
  protected readonly values = signal<W2Values>(blankW2Values());
  protected readonly notes = signal<string[]>([]);
  protected readonly busy = signal(false);
  protected readonly progress = signal(0);
  protected readonly error = signal('');
  protected readonly showProblems = signal(false);

  protected readonly saved = this.session.w2List;
  protected readonly canAddMore = computed(() => this.saved().length < maxW2);
  protected readonly problems = computed(() => problemsInValues(this.values()));

  async ngOnInit(): Promise<void> {
    if (!this.quiz.isComplete()) {
      void this.router.navigate(['/check']);
      return;
    }
    await this.session.load();
  }

  protected wages(value: number | null | undefined): string {
    return value == null ? '' : `Wages ${formatDollars(value)}`;
  }

  protected typeIt(): void {
    this.values.set(blankW2Values());
    this.notes.set(['Copy each box from your paper W-2. Boxes you do not have can stay empty.']);
    this.showProblems.set(false);
    this.error.set('');
    this.mode.set('check');
  }

  protected cancel(): void {
    this.error.set('');
    this.mode.set('list');
  }

  protected async onFile(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    this.error.set('');
    const isPhoto = file.type.startsWith('image/');
    if (!isPhoto && !file.name.toLowerCase().endsWith('.pdf')) {
      this.error.set('That file is not a PDF or a photo. You can tap "I will type it myself".');
      return;
    }
    if (file.size > (isPhoto ? maxPhotoBytes : maxBytes)) {
      this.error.set(
        isPhoto
          ? 'That photo is too large. Try a smaller one.'
          : 'That file is too large. A W-2 PDF is normally under 1 MB.',
      );
      return;
    }

    this.busy.set(true);
    this.progress.set(0);
    try {
      if (isPhoto) await this.fillFromPhoto(file);
      else await this.fillFromPdf(file);
      this.showProblems.set(false);
      this.mode.set('check');
    } catch (e) {
      this.error.set(
        (e as ApiProblem).messages?.[0] ?? 'We could not read that file. You can type it instead.',
      );
    } finally {
      this.busy.set(false);
      this.progress.set(0);
    }
  }

  private async fillFromPdf(file: File): Promise<void> {
    const parsed = await this.session.readW2(file);
    this.values.set(valuesFromParsed(parsed));
    this.notes.set(parsed.warnings);
  }

  private async fillFromPhoto(file: File): Promise<void> {
    const reading = await this.photos.read(file, (done) =>
      this.progress.set(Math.round(done * 100)),
    );
    this.values.set({ ...blankW2Values(), ...reading.values });
    this.notes.set(reading.notes);
  }

  protected async save(): Promise<void> {
    this.showProblems.set(true);
    if (this.problems().length > 0) return;

    this.busy.set(true);
    this.error.set('');
    try {
      await this.session.saveW2(toSessionW2(this.values()));
      this.values.set(blankW2Values());
      this.mode.set('list');
    } catch (e) {
      this.error.set((e as ApiProblem).messages?.[0] ?? 'We could not save that. Try again.');
    } finally {
      this.busy.set(false);
    }
  }

  protected async remove(id: string): Promise<void> {
    this.busy.set(true);
    try {
      await this.session.removeW2(id);
    } catch (e) {
      this.error.set((e as ApiProblem).messages?.[0] ?? 'We could not remove that. Try again.');
    } finally {
      this.busy.set(false);
    }
  }
}
