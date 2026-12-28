import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ApiProblem, FilerRole, FilingStatus, ParsedW2 } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { formatDollars } from '@shared/utilities/money';
import { blockersInW2, isValidBirthDate, leftOutBox12, missingFromW2 } from './w2-import.mapping';
import { BrowserSession } from '@core/browser-session/browser-session.service';
import { QuizSession } from '@core/quiz/quiz-session.service';
import { parsedFromSession } from '@shared/w2/w2-values';
import { QuizClaim } from '@app/store/quiz-claim.service';
import { W2ImportService } from './w2-import.service';

interface Slot {
  role: FilerRole;
  label: string;
  noun: string;
  fileName: string;
  parsed: ParsedW2 | null;
  busy: boolean;
  error: string;
  dateOfBirth: string;
}

const maxBytes = 5_000_000;

const nameKey = (w2: ParsedW2) =>
  `${w2.employee.firstName ?? ''} ${w2.employee.lastName ?? ''}`.trim().toLowerCase();
const sameName = (a: ParsedW2, b: ParsedW2) => nameKey(a) === nameKey(b);

// The API title ("One or more validation errors occurred") is useless alone; append the field details.
const describe = (problem: ApiProblem, fallback: string): string => {
  const details = Object.entries(problem.fields ?? {}).flatMap(([field, list]) =>
    list.map((message) => `${field}: ${message}`),
  );
  const parts = [...(problem.messages ?? []).slice(0, 1), ...details];
  return parts.length > 0 ? parts.join(' ') : fallback;
};

const emptySlot = (role: FilerRole, label: string, noun: string): Slot => ({
  role,
  label,
  noun,
  fileName: '',
  parsed: null,
  busy: false,
  error: '',
  dateOfBirth: '',
});

/** Starts a return from an uploaded W-2 PDF: read it, let the person confirm, then create everything the W-2 can fill in. */
@Component({
  selector: 'app-import-w2-page',
  imports: [FormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page">
      <h1>Start a return from your W-2</h1>
      <p class="muted lead">
        Upload the W-2 PDF from your employer. We read it, you check it, and your return is started
        with everything the W-2 can fill in. Your file is read and discarded; we do not keep it.
      </p>

      @if (error()) {
        <div class="banner error" role="alert">{{ error() }}</div>
      }

      <section class="card">
        <h2>How will you file?</h2>
        <div class="field">
          <label for="status">Filing status</label>
          <select id="status" [ngModel]="filingStatus()" (ngModelChange)="filingStatus.set($event)">
            <option value="Single">Single</option>
            <option value="HeadOfHousehold">Head of household</option>
            <option value="MarriedFilingJointly">Married filing jointly (two W-2s)</option>
          </select>
          <span class="hint"
            >You can change this later; you will confirm it again in the next steps.</span
          >
        </div>
      </section>

      @for (slot of visibleSlots(); track slot.role; let i = $index) {
        <section class="card">
          <h2>{{ slot.label }}</h2>

          <label class="drop" [class.has-file]="slot.parsed">
            <input
              type="file"
              accept="application/pdf,.pdf"
              [disabled]="slot.busy"
              (change)="onFile($event, i)"
            />
            <span>
              @if (slot.busy) {
                Reading {{ slot.fileName }}…
              } @else if (slot.parsed) {
                {{ slot.fileName }} · choose a different file
              } @else {
                Choose a W-2 PDF
              }
            </span>
          </label>
          @if (slot.error) {
            <div class="banner error" role="alert">{{ slot.error }}</div>
          }

          @if (slot.parsed; as w2) {
            <h3>What we found</h3>
            <dl class="found">
              <dt>Name</dt>
              <dd>{{ w2.employee.firstName }} {{ w2.employee.lastName }}</dd>
              <dt>Social Security number</dt>
              <dd>
                ***-**-****
                <span class="muted">We never keep it. You type it yourself when you print.</span>
              </dd>
              <dt>Employer</dt>
              <dd>
                {{ w2.employer.name }}
                @if (w2.employer.ein) {
                  <span class="muted">({{ w2.employer.ein }})</span>
                }
              </dd>
              <dt>Tax year</dt>
              <dd>{{ w2.taxYear ?? 'Not found' }}</dd>
              <dt>Box 1 · Wages</dt>
              <dd>{{ money(w2.box1Wages) }}</dd>
              <dt>Box 2 · Federal tax withheld</dt>
              <dd>{{ money(w2.box2FederalTaxWithheld) }}</dd>
              <dt>Box 3 · Social Security wages</dt>
              <dd>{{ money(w2.box3SocialSecurityWages) }}</dd>
              <dt>Box 4 · Social Security tax</dt>
              <dd>{{ money(w2.box4SocialSecurityTaxWithheld) }}</dd>
              <dt>Box 5 · Medicare wages</dt>
              <dd>{{ money(w2.box5MedicareWages) }}</dd>
              <dt>Box 6 · Medicare tax</dt>
              <dd>{{ money(w2.box6MedicareTaxWithheld) }}</dd>
            </dl>

            @for (warning of w2.warnings; track warning) {
              <div class="banner" role="status">{{ warning }}</div>
            }
            @if (leftOut(w2).length > 0) {
              <p class="muted">
                Box 12 entries {{ leftOut(w2).join(', ') }} are for your records and do not change
                your return, so we leave them out.
              </p>
            }
            @for (blocker of blockers(w2); track blocker) {
              <div class="banner error" role="alert">{{ blocker }}</div>
            }

            <div class="field">
              <label [for]="'dob' + i">Date of birth</label>
              <input
                [id]="'dob' + i"
                type="date"
                [ngModel]="slot.dateOfBirth"
                (ngModelChange)="patch(i, { dateOfBirth: $event })"
              />
              <span class="hint">A W-2 does not show it, and the return needs it.</span>
            </div>
          }
          @if (i === 0 && moreW2s().length > 0) {
            <h3>Your other W-2s</h3>
            <p class="muted">You already checked these. We add them too.</p>
            <ul>
              @for (more of moreW2s(); track $index) {
                <li>
                  {{ more.parsed.employer.name }}, wages {{ money(more.parsed.box1Wages) }}
                  ({{ more.parsed.employee.firstName }})
                </li>
              }
            </ul>
          }
        </section>
      }

      @if (problems().length > 0 && anyFile()) {
        <div class="banner" role="status">
          <strong>Before you can continue:</strong>
          <ul>
            @for (problem of problems(); track problem) {
              <li>{{ problem }}</li>
            }
          </ul>
        </div>
      }

      <div class="actions">
        <a routerLink="/returns">Cancel</a>
        <button class="primary" type="button" [disabled]="!canCreate()" (click)="create()">
          {{ busy() ? 'Creating your return…' : 'Create my return' }}
        </button>
      </div>
      <p class="muted next-note">
        @if (answeredBefore()) {
          Next you will check your household, W-2 and extras, then review and print. Anything a W-2
          cannot tell us, such as people you support, is asked there.
        } @else {
          Next you will answer a short fit check, then confirm your household, filing status, W-2
          and extras before reviewing and printing. Anything a W-2 cannot tell us, such as
          dependents, is asked there.
        }
      </p>
    </main>
  `,
  styles: `
    .lead {
      max-width: 60ch;
    }
    .drop {
      display: block;
      cursor: pointer;
      padding: 20px;
      text-align: center;
      border: 2px dashed var(--color-border);
      border-radius: var(--radius);
      background: var(--color-surface-alt);
    }
    .drop:hover,
    .drop:focus-within {
      border-color: var(--color-primary);
    }
    .drop.has-file {
      border-style: solid;
    }
    .drop input {
      position: absolute;
      width: 1px;
      height: 1px;
      opacity: 0;
    }
    h3 {
      margin-top: 20px;
    }
    .found {
      display: grid;
      grid-template-columns: minmax(0, 2fr) minmax(0, 3fr);
      overflow-wrap: anywhere;
      gap: 6px 20px;
      margin: 0 0 12px;
    }
    .found dt {
      color: var(--color-text-muted);
    }
    .found dd {
      margin: 0;
      font-variant-numeric: tabular-nums;
    }
    .banner ul {
      margin: 6px 0 0;
      padding-left: 20px;
    }
    .next-note {
      font-size: 0.9rem;
    }
  `,
})
export class ImportW2Page {
  private readonly api = inject(TaxApiService);
  private readonly importer = inject(W2ImportService);
  private readonly router = inject(Router);
  private readonly claim = inject(QuizClaim);
  private readonly quiz = inject(QuizSession);
  private readonly browserSession = inject(BrowserSession);
  protected readonly answeredBefore = this.quiz.isComplete;

  protected readonly filingStatus = signal<FilingStatus>('Single');
  protected readonly slots = signal<Slot[]>([
    emptySlot('Primary', 'Your W-2', 'your W-2'),
    emptySlot('Spouse', "Your spouse's W-2", "your spouse's W-2"),
  ]);
  protected readonly supportedYears = signal<Record<number, boolean>>({});
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected readonly visibleSlots = computed(() =>
    this.filingStatus() === 'MarriedFilingJointly' ? this.slots() : this.slots().slice(0, 1),
  );
  /** W-2s checked before sign-up that do not have a slot of their own (a person can have several jobs). */
  private readonly others = signal<ParsedW2[]>([]);
  protected readonly moreW2s = computed<{ role: FilerRole; parsed: ParsedW2 }[]>(() => {
    const spouse = this.filingStatus() === 'MarriedFilingJointly' ? this.slots()[1].parsed : null;
    return this.others()
      .filter((w2) => w2 !== spouse)
      .map((parsed) => ({
        role: spouse && sameName(parsed, spouse) ? 'Spouse' : 'Primary',
        parsed,
      }));
  });

  protected readonly anyFile = computed(() => this.visibleSlots().some((s) => s.fileName !== ''));

  /** Everything still stopping "Create my return", in the order the person would fix it. */
  protected readonly problems = computed(() => {
    const problems: string[] = [];
    const supported = this.supportedYears();
    const years = new Set<number>();

    for (const slot of this.visibleSlots()) {
      const w2 = slot.parsed;
      if (!w2) {
        problems.push(`Add ${slot.noun}.`);
        continue;
      }
      const missing = missingFromW2(w2);
      if (missing.length > 0)
        problems.push(
          `We could not read ${missing.join(', ')} from ${slot.noun}. Start a return without importing and enter it by hand.`,
        );
      problems.push(...blockersInW2(w2));
      if (w2.taxYear == null) problems.push(`We could not find the tax year on ${slot.noun}.`);
      else {
        years.add(w2.taxYear);
        if (supported[w2.taxYear] === false)
          problems.push(`We do not support tax year ${w2.taxYear} yet.`);
      }
      if (!isValidBirthDate(slot.dateOfBirth))
        problems.push(
          `Enter a date of birth for ${slot.role === 'Primary' ? 'you' : 'your spouse'}.`,
        );
    }
    for (const { parsed } of this.moreW2s()) {
      problems.push(...blockersInW2(parsed));
      if (parsed.taxYear != null) years.add(parsed.taxYear);
    }
    if (years.size > 1) problems.push('Your W-2s are for different tax years.');
    return problems;
  });

  protected readonly canCreate = computed(() => !this.busy() && this.problems().length === 0);

  constructor() {
    // W-2s the person already checked before making an account fill the slots, so nothing is uploaded twice. The
    // Social Security number was never part of them.
    const kept = this.browserSession.takeHandoff();
    if (kept.length > 0) {
      const [first, ...rest] = kept.map(parsedFromSession);
      // A W-2 with another name on it is most likely the spouse's, on a joint return.
      const second = rest.find((w2) => !sameName(w2, first)) ?? rest[0];
      this.others.set(rest);
      this.slots.update((slots) =>
        slots.map((slot, i) => {
          const parsed = i === 0 ? first : second;
          return parsed ? { ...slot, parsed, fileName: 'The W-2 you checked' } : slot;
        }),
      );
      for (const year of new Set(kept.map((w) => w.taxYear).filter((y): y is number => y != null)))
        void this.checkYear(year);
    }
  }

  protected money(value: number | null | undefined): string {
    return value == null ? 'Not found' : formatDollars(value);
  }

  protected leftOut(w2: ParsedW2): string[] {
    return leftOutBox12(w2);
  }

  protected blockers(w2: ParsedW2): string[] {
    return blockersInW2(w2);
  }

  protected patch(index: number, change: Partial<Slot>): void {
    this.slots.update((slots) => slots.map((s, i) => (i === index ? { ...s, ...change } : s)));
  }

  protected async onFile(event: Event, index: number): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = ''; // lets the same file be chosen again after a fix
    if (!file) return;

    this.error.set('');
    if (!file.name.toLowerCase().endsWith('.pdf')) {
      this.patch(index, { error: 'Choose a PDF file.', parsed: null, fileName: file.name });
      return;
    }
    if (file.size > maxBytes) {
      this.patch(index, {
        error: 'That file is too large. A W-2 PDF is normally under 1 MB.',
        parsed: null,
        fileName: file.name,
      });
      return;
    }

    this.patch(index, { busy: true, error: '', parsed: null, fileName: file.name });
    try {
      const parsed = await firstValueFrom(this.api.parseW2(file));
      this.patch(index, { parsed });
      if (parsed.taxYear != null) await this.checkYear(parsed.taxYear);
    } catch (e) {
      const problem = e as ApiProblem;
      this.patch(index, { error: describe(problem, 'We could not read that file.') });
    } finally {
      this.patch(index, { busy: false });
    }
  }

  protected async create(): Promise<void> {
    if (!this.canCreate()) return;
    const people = this.visibleSlots().map((s) => ({
      role: s.role,
      parsed: s.parsed!,
      dateOfBirth: s.dateOfBirth,
    }));
    const more = this.moreW2s();

    this.busy.set(true);
    this.error.set('');
    try {
      const id = await this.importer.createReturn(
        people[0].parsed.taxYear!,
        this.filingStatus(),
        people,
        more,
      );
      // Answering the fit check is the person's job, never something an import skips. If they already answered it
      // before making an account, those answers are saved and the API checks them; otherwise it is asked now.
      const answered = await this.claim.applyTo(id);
      await this.router.navigate(['/return', id, answered ? 'household' : 'fit']);
    } catch (e) {
      this.error.set(describe(e as ApiProblem, 'We could not create your return.'));
      this.busy.set(false);
    }
  }

  private async checkYear(year: number): Promise<void> {
    if (year in this.supportedYears()) return;
    try {
      await firstValueFrom(this.api.getTaxYear(year));
      this.supportedYears.update((m) => ({ ...m, [year]: true }));
    } catch (e) {
      // A 404 means no rules for that year. Any other failure is left unknown rather than blocking the person.
      if ((e as ApiProblem).status === 404)
        this.supportedYears.update((m) => ({ ...m, [year]: false }));
    }
  }
}
