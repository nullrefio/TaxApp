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
import { Router } from '@angular/router';
import { startWith } from 'rxjs';
import { Box12Code, FilerRole, W2, W2Fields } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { formatDollars } from '@shared/utilities/money';
import { applyProblem } from '@shared/components/field-errors';
import { checkW2 } from './w2-checks';

const box12Codes: Box12Code[] = [
  'D', 'E', 'F', 'G', 'S', 'AA', 'BB', 'EE', 'TP', 'TT', 'C', 'DD', 'J', 'P', 'V', 'Y', 'A', 'B', 'M', 'N', 'W',
];

const boxes = [
  { name: 'box1Wages', label: 'Box 1 Wages, tips, other compensation' },
  { name: 'box2FederalTaxWithheld', label: 'Box 2 Federal income tax withheld' },
  { name: 'box3SocialSecurityWages', label: 'Box 3 Social security wages' },
  { name: 'box4SocialSecurityTaxWithheld', label: 'Box 4 Social security tax withheld' },
  { name: 'box5MedicareWages', label: 'Box 5 Medicare wages and tips' },
  { name: 'box6MedicareTaxWithheld', label: 'Box 6 Medicare tax withheld' },
  { name: 'box7SocialSecurityTips', label: 'Box 7 Social security tips' },
  { name: 'box8AllocatedTips', label: 'Box 8 Allocated tips' },
  { name: 'box10DependentCareBenefits', label: 'Box 10 Dependent care benefits' },
] as const;

const entryGroup = (fb: FormBuilder['nonNullable'], code: Box12Code = 'TP', amount = 0) =>
  fb.group({ code: [code], amount: [amount, [Validators.required, Validators.min(0)]] });

@Component({
  selector: 'app-w2-step',
  imports: [ReactiveFormsModule, StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>Your W-2s</h2>
      @for (w2 of w2s(); track w2.w2Id) {
        <div class="card row">
          <div>
            <strong>{{ w2.employerName }}</strong> ({{ w2.filerRole }}) — wages
            {{ money(w2.box1Wages) }}, federal tax withheld {{ money(w2.box2FederalTaxWithheld) }}
          </div>
          <div>
            <button type="button" (click)="edit(w2)">Edit</button>
            <button type="button" class="danger" (click)="remove(w2)">Delete</button>
          </div>
        </div>
      } @empty {
        <p class="muted">
          Enter a W-2 for each job on the return. If someone worked for two employers, add both. No W-2? Go
          on to enter other income, such as Social Security, a pension or interest.
        </p>
      }
    </section>

    @if (editing()) {
      <form class="card" [formGroup]="form" (ngSubmit)="save()">
        <h3>{{ editingId() ? 'Edit W-2' : 'Add a W-2' }}</h3>
        @if (joint()) {
          <div class="field">
            <label for="role">Whose W-2 is this?</label>
            <select id="role" formControlName="filerRole">
              <option value="Primary">{{ nameOf('Primary') }}</option>
              <option value="Spouse">{{ nameOf('Spouse') }}</option>
            </select>
          </div>
        }
        <div class="row">
          <div class="field">
            <label for="employer">Employer name</label
            ><input id="employer" formControlName="employerName" />
            @if (form.controls.employerName.getError('server')) {
              <span class="error">{{ form.controls.employerName.getError('server') }}</span>
            }
          </div>
          <div class="field">
            <label for="ein">Employer EIN (optional)</label
            ><input id="ein" formControlName="employerEin" />
          </div>
        </div>
        <div class="row">
          @for (box of boxes; track box.name) {
            <div class="field">
              <label [for]="box.name">{{ box.label }}</label>
              <input
                [id]="box.name"
                type="number"
                min="0"
                step="0.01"
                [formControlName]="box.name"
              />
              @if (form.controls[box.name].getError('server')) {
                <span class="error">{{ form.controls[box.name].getError('server') }}</span>
              }
            </div>
          }
        </div>

        <h4>Box 12</h4>
        <div formArrayName="box12Entries">
          @for (entry of box12.controls; track entry; let i = $index) {
            <div class="row" [formGroupName]="i">
              <div class="field">
                <label [for]="'code' + i">Code</label>
                <select [id]="'code' + i" formControlName="code">
                  @for (code of box12Codes; track code) {
                    <option [value]="code">{{ code }}</option>
                  }
                </select>
              </div>
              <div class="field">
                <label [for]="'amt' + i">Amount</label
                ><input
                  [id]="'amt' + i"
                  type="number"
                  min="0"
                  step="0.01"
                  formControlName="amount"
                />
              </div>
              <button type="button" (click)="box12.removeAt(i)">Remove</button>
            </div>
          }
        </div>
        @if (box12.length < 4) {
          <button type="button" (click)="addBox12()">Add a box 12 entry</button>
        }
        @if (hasTipsOrOvertime()) {
          <p class="muted">
            Codes TP (qualified tips) and TT (qualified overtime) are used for the Schedule 1-A
            deductions. TP needs the box 14b occupation code below.
          </p>
        }

        <div class="row">
          <div class="field">
            <label for="b14b">Box 14b tipped occupation code (if shown)</label
            ><input id="b14b" formControlName="box14bOccupationCode" />
          </div>
          <div class="field">
            <label
              ><input type="checkbox" role="switch" formControlName="isStatutoryEmployee" /> Box 13 Statutory
              employee is checked</label
            >
          </div>
          <div class="field">
            <label
              ><input type="checkbox" role="switch" formControlName="isRetirementPlan" /> Box 13 Retirement
              plan is checked</label
            >
          </div>
        </div>

        @for (check of checks(); track check.message) {
          <div class="banner" [class.error]="check.kind === 'stop'" role="alert">
            {{ check.message }}
            @if (check.kind === 'stop') {
              <span>
                Try
                <a
                  href="https://www.irs.gov/filing/free-file-do-your-federal-taxes-for-free"
                  target="_blank"
                  rel="noopener"
                  >IRS Free File</a
                >
                or <a href="https://www.irs.gov/vita" target="_blank" rel="noopener">VITA</a>.</span
              >
            }
          </div>
        }

        <div class="actions">
          <button type="button" (click)="cancel()">Cancel</button>
          <button
            class="primary"
            type="submit"
            [disabled]="form.invalid || hasStop() || store.saving()"
          >
            Save W-2
          </button>
        </div>
      </form>
    } @else {
      <button type="button" (click)="startNew()">Add a W-2</button>
    }

    <app-step-actions
      [back]="['../status']"
      [disabled]="editing() || store.saving()"
      (next)="next()"
    />
  `,
})
export class W2Step {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly destroyRef = inject(DestroyRef);

  protected readonly boxes = boxes;
  protected readonly box12Codes = box12Codes;
  protected readonly money = formatDollars;
  protected readonly editing = signal(false);
  protected readonly editingId = signal<string | null>(null);

  protected readonly w2s = computed(() => this.store.taxReturn()?.w2s ?? []);
  protected readonly joint = computed(
    () => this.store.taxReturn()?.filingStatus === 'MarriedFilingJointly',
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

  protected nameOf(role: FilerRole): string {
    const filer = this.store.taxReturn()?.filers.find((f) => f.role === role);
    return filer ? `${filer.firstName} ${filer.lastName}` : role;
  }

  protected addBox12(): void {
    this.box12.push(entryGroup(this.fb));
  }

  protected startNew(): void {
    this.form.reset();
    this.box12.clear();
    this.form.controls.filerRole.setValue('Primary');
    this.editingId.set(null);
    this.editing.set(true);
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
    this.editing.set(true);
  }

  protected cancel(): void {
    this.editing.set(false);
  }

  protected async save(): Promise<void> {
    if (this.form.invalid || this.hasStop()) return;
    const raw = this.form.getRawValue();
    const fields: W2Fields = {
      ...raw,
      filerRole: this.joint() ? raw.filerRole : 'Primary',
      employerEin: raw.employerEin || null,
      box14bOccupationCode: raw.box14bOccupationCode || null,
    };
    if (await this.store.saveW2(this.editingId(), fields)) this.editing.set(false);
    else if (this.store.problem()) {
      const rest = applyProblem(this.store.problem()!, this.form.controls);
      this.store.problem.set({ ...this.store.problem()!, messages: rest, fields: {} });
    }
  }

  protected async remove(w2: W2): Promise<void> {
    if (confirm(`Delete the W-2 from ${w2.employerName}?`)) await this.store.deleteW2(w2.w2Id);
  }

  protected next(): void {
    void this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'income']);
  }
}
