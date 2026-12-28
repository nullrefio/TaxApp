import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { startWith } from 'rxjs';
import { Box12Code, FilerRole, W2, W2Fields } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { W2Diagram } from '@shared/components/w2-diagram.component';
import { formatDollars } from '@shared/utilities/money';
import { applyProblem } from '@shared/components/field-errors';
import { checkW2 } from './w2-checks';
import { W2Screen, hasOtherBoxes, w2Screens } from './w2-flow';

const box12Codes: Box12Code[] = [
  'D', 'E', 'F', 'G', 'S', 'AA', 'BB', 'EE', 'TP', 'TT', 'C', 'DD', 'J', 'P', 'V', 'Y', 'A', 'B', 'M', 'N', 'W',
];

const entryGroup = (fb: FormBuilder['nonNullable'], code: Box12Code = 'TP', amount = 0) =>
  fb.group({ code: [code], amount: [amount, [Validators.required, Validators.min(0)]] });

@Component({
  selector: 'app-w2-step',
  imports: [ReactiveFormsModule, RouterLink, W2Diagram],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .question {
      font-size: 1.6rem;
      margin: 0 0 8px;
    }
    .help {
      margin: 0 0 16px;
      color: var(--color-text-muted);
      font-size: 1.05rem;
    }
    .stack {
      display: flex;
      flex-direction: column;
    }
    .count {
      margin: 0 0 8px;
      color: var(--color-text-muted);
      font-size: 0.9rem;
    }
    input[type='text'],
    input[type='number'],
    select {
      font-size: 1.3rem;
      min-height: 52px;
    }
    .choices {
      display: grid;
      gap: 12px;
      margin: 16px 0;
    }
    .choices button,
    .nav button.primary {
      min-height: 56px;
      font-size: 1.1rem;
    }
    .nav {
      display: flex;
      gap: 12px;
      justify-content: space-between;
      align-items: center;
      margin-top: 24px;
    }
    .nav .primary {
      flex: 1;
      max-width: 60%;
    }
    .job {
      display: flex;
      gap: 12px;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      margin-bottom: 12px;
    }
    .job .name {
      font-weight: 600;
      font-size: 1.1rem;
    }
    .summary {
      list-style: none;
      padding: 0;
      margin: 0 0 16px;
      display: grid;
      gap: 8px;
    }
    .summary li {
      display: flex;
      gap: 12px;
      justify-content: space-between;
      align-items: center;
      padding: 8px 0;
      border-bottom: 1px solid var(--color-border);
    }
  `,
  template: `
    @if (mode() === 'list') {
      <section class="card">
        <h2 class="question">Your W-2s</h2>
        @for (w2 of w2s(); track w2.w2Id) {
          <div class="card job">
            <div>
              <div class="name">{{ w2.employerName }}</div>
              <div class="muted">
                @if (joint()) {
                  {{ nameOf(w2.filerRole) }} ·
                }
                Wages {{ money(w2.box1Wages) }}
              </div>
            </div>
            <div>
              <button type="button" (click)="edit(w2)">Change</button>
              <button type="button" class="danger" (click)="remove(w2)">Remove</button>
            </div>
          </div>
        }
        @if (askMore()) {
          <h3>Is there anything else to add?</h3>
          <p class="help">
            Answer Yes if you had bank interest, Social Security, a pension, unemployment, stock sales, an IRA, student
            loan interest, college costs or child care costs. Most people with just W-2s answer No.
          </p>
          <div class="choices">
            <button type="button" (click)="more()">Yes, add more</button>
            <button type="button" class="primary" [disabled]="store.saving()" (click)="finish()">
              No, show me my return
            </button>
          </div>
          <div class="nav">
            <button type="button" (click)="askMore.set(false)">Back</button>
          </div>
        } @else {
          <h3>{{ joint() ? 'Did you or your spouse have another W-2?' : 'Did you have another W-2 in ' + year() + '?' }}</h3>
          <p class="help">
            Changed jobs? You get one W-2 from each employer. Add every one, even for a short job.
          </p>
          <div class="choices">
            <button type="button" (click)="startNew()">Yes, add another W-2</button>
            <button type="button" class="primary" [disabled]="store.saving()" (click)="askMore.set(true)">
              No, that's all
            </button>
          </div>
          <div class="nav">
            <a [routerLink]="['../status']">Back</a>
          </div>
        }
      </section>
    } @else {
      <section class="card">
        <p class="count">W-2 {{ w2s().length + (editingId() ? 0 : 1) }} · question {{ step() + 1 }} of {{ screens().length }}</p>
        <form [formGroup]="form" (ngSubmit)="submit()">
          <div class="stack">
          @switch (screen()) {
            @case ('who') {
              <h2 class="question">Whose W-2 is this?</h2>
              <div class="choices">
                <button type="button" [class.primary]="form.controls.filerRole.value === 'Primary'" (click)="pickRole('Primary')">
                  {{ nameOf('Primary') }}
                </button>
                <button type="button" [class.primary]="form.controls.filerRole.value === 'Spouse'" (click)="pickRole('Spouse')">
                  {{ nameOf('Spouse') }}
                </button>
              </div>
            }
            @case ('employer') {
              <h2 class="question">Who paid you?</h2>
              <p class="help">Type the employer's name. Look in box c, on the left.</p>
              <app-w2-diagram [highlight]="['c']" [after]="true" />
              <div class="field">
                <label for="employer">Employer name</label>
                <input id="employer" type="text" autocomplete="off" formControlName="employerName" />
                @if (form.controls.employerName.getError('server')) {
                  <span class="error">{{ form.controls.employerName.getError('server') }}</span>
                }
              </div>
            }
            @case ('wages') {
              <h2 class="question">How much is in box 1?</h2>
              <p class="help">Box 1 is "Wages, tips, other compensation." Type the number. Leave out the $ sign.</p>
              <app-w2-diagram [highlight]="['1']" [after]="true" />
              <div class="field">
                <label for="box1">Box 1 · Wages</label>
                <input id="box1" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box1Wages" />
              </div>
            }
            @case ('withheld') {
              <h2 class="question">How much is in box 2?</h2>
              <p class="help">Box 2 is the tax already taken out of your pay and sent to the IRS. If it is empty, type 0.</p>
              <app-w2-diagram [highlight]="['2']" [after]="true" />
              <div class="field">
                <label for="box2">Box 2 · Federal tax withheld</label>
                <input id="box2" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box2FederalTaxWithheld" />
              </div>
            }
            @case ('medicare') {
              <h2 class="question">Boxes 3, 4, 5 and 6</h2>
              <p class="help">These are the Social Security and Medicare boxes. Type each number.</p>
              <app-w2-diagram [highlight]="['3', '4', '5', '6']" [after]="true" />
              <div class="field">
                <label for="box3">Box 3 · Social Security wages</label>
                <input id="box3" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box3SocialSecurityWages" />
              </div>
              <div class="field">
                <label for="box4">Box 4 · Social Security tax withheld</label>
                <input id="box4" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box4SocialSecurityTaxWithheld" />
              </div>
              <div class="field">
                <label for="box5">Box 5 · Medicare wages</label>
                <input id="box5" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box5MedicareWages" />
              </div>
              <div class="field">
                <label for="box6">Box 6 · Medicare tax withheld</label>
                <input id="box6" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box6MedicareTaxWithheld" />
              </div>
              @for (check of checks(); track check.message) {
                @if (check.kind === 'warning') {
                  <div class="banner" role="alert">{{ check.message }}</div>
                }
              }
            }
            @case ('ask-other') {
              <h2 class="question">Is anything in boxes 7, 8, 10, 12 or 13?</h2>
              <p class="help">
                Most W-2s have nothing there. Box 12 has a letter, like D or W. Box 13 has small check boxes.
              </p>
              <app-w2-diagram [highlight]="['7', '8', '10', '12', '13']" />
              <div class="choices">
                <button type="button" [class.primary]="askAnswer() === false" (click)="answerOther(false)">
                  No, they are empty
                </button>
                <button type="button" [class.primary]="askAnswer() === true" (click)="answerOther(true)">
                  Yes, something is there
                </button>
              </div>
            }
            @case ('other') {
              <h2 class="question">The other boxes</h2>
              <p class="help">Fill in only what is on your W-2. Leave the rest at 0.</p>
              <div class="field">
                <label for="box7">Box 7 · Social Security tips</label>
                <input id="box7" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box7SocialSecurityTips" />
              </div>
              <div class="field">
                <label for="box8">Box 8 · Allocated tips</label>
                <input id="box8" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box8AllocatedTips" />
              </div>
              <div class="field">
                <label for="box10">Box 10 · Dependent care benefits</label>
                <input id="box10" type="number" inputmode="decimal" min="0" step="0.01" (focus)="selectAll($event)" formControlName="box10DependentCareBenefits" />
              </div>

              <h3>Box 12 · letters and amounts</h3>
              <div formArrayName="box12Entries">
                @for (entry of box12.controls; track entry; let i = $index) {
                  <div class="row" [formGroupName]="i">
                    <div class="field">
                      <label [for]="'code' + i">Letter</label>
                      <select [id]="'code' + i" formControlName="code">
                        @for (code of box12Codes; track code) {
                          <option [value]="code">{{ code }}</option>
                        }
                      </select>
                    </div>
                    <div class="field">
                      <label [for]="'amt' + i">Amount</label>
                      <input [id]="'amt' + i" type="number" inputmode="decimal" min="0" step="0.01" formControlName="amount" />
                    </div>
                    <button type="button" (click)="box12.removeAt(i)">Remove</button>
                  </div>
                }
              </div>
              @if (box12.length < 4) {
                <button type="button" (click)="addBox12()">Add a box 12 letter</button>
              }
              @if (hasTipsOrOvertime()) {
                <p class="muted">
                  TP is tips and TT is overtime. A 2025 W-2 may show these in box 14 or on a separate sheet
                  instead. If so, type that amount here as TP (tips) or TT (overtime).
                </p>
                <div class="field">
                  <label for="b14b">Box 14b · Occupation code (only if your W-2 has one)</label>
                  <input id="b14b" type="text" autocomplete="off" formControlName="box14bOccupationCode" />
                </div>
              }

              <h3>Box 13 · check boxes</h3>
              <div class="field">
                <label><input type="checkbox" formControlName="isRetirementPlan" /> Retirement plan is checked</label>
              </div>
              <div class="field">
                <label><input type="checkbox" formControlName="isStatutoryEmployee" /> Statutory employee is checked</label>
              </div>
            }
            @case ('check') {
              <h2 class="question">Check this W-2</h2>
              <p class="help">Make sure these match your W-2. Tap Change to fix one.</p>
              <ul class="summary">
                <li>
                  <span>Employer: <b>{{ form.controls.employerName.value }}</b></span>
                  <button type="button" (click)="goTo('employer')">Change</button>
                </li>
                <li>
                  <span>Box 1 · Wages: <b>{{ money(form.controls.box1Wages.value) }}</b></span>
                  <button type="button" (click)="goTo('wages')">Change</button>
                </li>
                <li>
                  <span>Box 2 · Tax withheld: <b>{{ money(form.controls.box2FederalTaxWithheld.value) }}</b></span>
                  <button type="button" (click)="goTo('withheld')">Change</button>
                </li>
                <li>
                  <span>
                    Boxes 3 to 6:
                    <b>{{ money(form.controls.box3SocialSecurityWages.value) }}, {{ money(form.controls.box4SocialSecurityTaxWithheld.value) }}, {{ money(form.controls.box5MedicareWages.value) }}, {{ money(form.controls.box6MedicareTaxWithheld.value) }}</b>
                  </span>
                  <button type="button" (click)="goTo('medicare')">Change</button>
                </li>
                <li>
                  <span>Other boxes: <b>{{ askAnswer() ? 'Filled in' : 'Empty' }}</b></span>
                  <button type="button" (click)="goTo(askAnswer() ? 'other' : 'ask-other')">Change</button>
                </li>
              </ul>
              @for (check of checks(); track check.message) {
                <div class="banner" [class.error]="check.kind === 'stop'" role="alert">
                  {{ check.message }}
                  @if (check.kind === 'stop') {
                    <span>
                      Try
                      <a href="https://www.irs.gov/filing/free-file-do-your-federal-taxes-for-free" target="_blank" rel="noopener">IRS Free File</a>
                      or <a href="https://www.irs.gov/vita" target="_blank" rel="noopener">VITA</a>.
                    </span>
                  }
                </div>
              }
              @for (message of serverErrors(); track message) {
                <div class="banner error" role="alert">{{ message }}</div>
              }
            }
          }
          </div>

          <div class="nav">
            <button type="button" (click)="back()">Back</button>
            @if (screen() === 'check') {
              <button class="primary" type="submit" [disabled]="form.invalid || hasStop() || store.saving()">
                Save this W-2
              </button>
            } @else if (screen() !== 'ask-other' && screen() !== 'who') {
              <button class="primary" type="submit" [disabled]="!canContinue()">Continue</button>
            }
          </div>
        </form>
      </section>
    }
  `,
})
export class W2Step {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly destroyRef = inject(DestroyRef);

  protected readonly box12Codes = box12Codes;
  protected readonly money = formatDollars;
  protected readonly editingId = signal<string | null>(null);
  protected readonly step = signal(0);
  protected readonly askAnswer = signal<boolean | null>(null);
  protected readonly serverErrors = signal<string[]>([]);
  /** After the last W-2: asks whether there is any other income or credit to add before going to the return. */
  protected readonly askMore = signal(false);

  protected readonly w2s = computed(() => this.store.taxReturn()?.w2s ?? []);
  protected readonly year = computed(() => this.store.taxReturn()?.taxYear);
  protected readonly joint = computed(
    () => this.store.taxReturn()?.filingStatus === 'MarriedFilingJointly',
  );
  protected readonly mode = signal<'list' | 'flow'>(
    (this.store.taxReturn()?.w2s.length ?? 0) > 0 ? 'list' : 'flow',
  );

  protected readonly screens = computed(() => w2Screens(this.joint(), this.askAnswer() === true));
  protected readonly screen = computed<W2Screen>(
    () => this.screens()[Math.min(this.step(), this.screens().length - 1)],
  );

  protected readonly form = this.fb.group({
    filerRole: ['Primary' as FilerRole],
    employerName: ['', Validators.required],
    employerEin: [''],
    box1Wages: [0, [Validators.required, Validators.min(0)]],
    box2FederalTaxWithheld: [0, [Validators.required, Validators.min(0)]],
    box3SocialSecurityWages: [0, [Validators.required, Validators.min(0)]],
    box4SocialSecurityTaxWithheld: [0, [Validators.required, Validators.min(0)]],
    box5MedicareWages: [0, [Validators.required, Validators.min(0)]],
    box6MedicareTaxWithheld: [0, [Validators.required, Validators.min(0)]],
    box7SocialSecurityTips: [0, [Validators.required, Validators.min(0)]],
    box8AllocatedTips: [0, [Validators.required, Validators.min(0)]],
    box10DependentCareBenefits: [0, [Validators.required, Validators.min(0)]],
    isStatutoryEmployee: false,
    isRetirementPlan: false,
    box14bOccupationCode: [''],
    box12Entries: new FormArray<ReturnType<typeof entryGroup>>([]),
  });

  protected get box12() {
    return this.form.controls.box12Entries;
  }

  private readonly value = toSignal(
    this.form.valueChanges.pipe(startWith(null), takeUntilDestroyed(this.destroyRef)),
  );
  protected readonly checks = computed(() => {
    this.value();
    return checkW2(this.form.getRawValue());
  });
  protected readonly hasStop = computed(() => this.checks().some((c) => c.kind === 'stop'));
  protected readonly hasTipsOrOvertime = computed(() => {
    this.value();
    return this.box12.controls.some(
      (c) => c.controls.code.value === 'TP' || c.controls.code.value === 'TT',
    );
  });

  /** The Continue button is on only when the boxes on this screen hold good numbers. */
  protected readonly canContinue = computed(() => {
    this.value();
    const c = this.form.controls;
    switch (this.screen()) {
      case 'employer':
        return c.employerName.value.trim().length > 0;
      case 'wages':
        return c.box1Wages.valid;
      case 'withheld':
        return c.box2FederalTaxWithheld.valid;
      case 'medicare':
        return (
          c.box3SocialSecurityWages.valid &&
          c.box4SocialSecurityTaxWithheld.valid &&
          c.box5MedicareWages.valid &&
          c.box6MedicareTaxWithheld.valid
        );
      case 'other':
        return (
          c.box7SocialSecurityTips.valid &&
          c.box8AllocatedTips.valid &&
          c.box10DependentCareBenefits.valid &&
          this.box12.valid
        );
      default:
        return true;
    }
  });

  protected nameOf(role: FilerRole): string {
    const filer = this.store.taxReturn()?.filers.find((f) => f.role === role);
    return filer ? `${filer.firstName} ${filer.lastName}` : role;
  }

  protected selectAll(event: Event): void {
    (event.target as HTMLInputElement).select();
  }

  protected addBox12(): void {
    this.box12.push(entryGroup(this.fb));
  }

  protected pickRole(role: FilerRole): void {
    this.form.controls.filerRole.setValue(role);
    this.goNext();
  }

  protected answerOther(yes: boolean): void {
    this.askAnswer.set(yes);
    if (!yes) this.clearOtherBoxes();
    this.goNext();
  }

  private clearOtherBoxes(): void {
    this.form.patchValue({
      box7SocialSecurityTips: 0,
      box8AllocatedTips: 0,
      box10DependentCareBenefits: 0,
      isStatutoryEmployee: false,
      isRetirementPlan: false,
      box14bOccupationCode: '',
    });
    this.box12.clear();
  }

  private goNext(): void {
    this.step.update((i) => Math.min(i + 1, this.screens().length - 1));
  }

  protected goTo(screen: W2Screen): void {
    this.step.set(Math.max(0, this.screens().indexOf(screen)));
  }

  protected back(): void {
    if (this.step() > 0) this.step.update((i) => i - 1);
    else if (this.w2s().length > 0) this.mode.set('list');
    else void this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'status']);
  }

  protected startNew(): void {
    this.form.reset();
    this.box12.clear();
    this.form.controls.filerRole.setValue('Primary');
    this.editingId.set(null);
    this.askAnswer.set(null);
    this.serverErrors.set([]);
    this.step.set(0);
    this.mode.set('flow');
  }

  protected edit(w2: W2): void {
    this.form.reset();
    this.box12.clear();
    this.form.patchValue({
      ...w2,
      employerEin: w2.employerEin ?? '',
      box14bOccupationCode: w2.box14bOccupationCode ?? '',
    });
    for (const entry of w2.box12Entries)
      this.box12.push(entryGroup(this.fb, entry.code, entry.amount));
    this.editingId.set(w2.w2Id);
    this.askAnswer.set(hasOtherBoxes(w2));
    this.serverErrors.set([]);
    this.goTo('check');
    this.mode.set('flow');
  }

  /** Enter or the Continue button: go to the next question, or save on the last one. */
  protected async submit(): Promise<void> {
    if (this.screen() !== 'check') {
      if (this.canContinue() && this.screen() !== 'ask-other' && this.screen() !== 'who') this.goNext();
      return;
    }
    await this.save();
  }

  private async save(): Promise<void> {
    if (this.form.invalid || this.hasStop()) return;
    const raw = this.form.getRawValue();
    const fields: W2Fields = {
      ...raw,
      filerRole: this.joint() ? raw.filerRole : 'Primary',
      employerEin: raw.employerEin || null,
      box14bOccupationCode: raw.box14bOccupationCode || null,
    };
    if (await this.store.saveW2(this.editingId(), fields)) {
      this.serverErrors.set([]);
      this.askMore.set(false);
      this.mode.set('list');
    } else if (this.store.problem()) {
      const rest = applyProblem(this.store.problem()!, this.form.controls);
      this.store.problem.set({ ...this.store.problem()!, messages: rest, fields: {} });
      const fromFields = Object.values(this.form.controls)
        .map((control) => control.getError('server') as string | null)
        .filter((message): message is string => !!message);
      this.serverErrors.set(fromFields);
    }
  }

  protected async remove(w2: W2): Promise<void> {
    if (!confirm(`Remove the W-2 from ${w2.employerName}?`)) return;
    if (await this.store.deleteW2(w2.w2Id) && this.w2s().length === 0) this.startNew();
  }

  /** Yes: go through the other-income and credit steps. */
  protected more(): void {
    void this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'income']);
  }

  /** No: skip those steps. The store knows the first step that still needs something (HSA details, otherwise review). */
  protected finish(): void {
    void this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, this.store.firstUnfinished()]);
  }
}
