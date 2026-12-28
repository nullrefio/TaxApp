import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { startWith } from 'rxjs';
import {
  DependentRelationship,
  DependentWrite,
  FilerWrite,
  FilingStatus,
} from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { HouseholdScreen, householdScreens } from './household-flow';

export function deriveFilingStatus(
  married: boolean,
  dependentCount: number,
  paidMoreThanHalf: boolean,
  spouseYearOfDeath: number | null = null,
): FilingStatus {
  if (married) return 'MarriedFilingJointly';
  if (spouseYearOfDeath !== null && dependentCount > 0) return 'QualifyingSurvivingSpouse';
  return dependentCount > 0 && paidMoreThanHalf ? 'HeadOfHousehold' : 'Single';
}

const relationships: { value: DependentRelationship; label: string }[] = [
  { value: 'Child', label: 'Son or daughter' },
  { value: 'Stepchild', label: 'Stepchild' },
  { value: 'FosterChild', label: 'Foster child' },
  { value: 'Sibling', label: 'Brother or sister' },
  { value: 'DescendantOfChildOrSibling', label: 'Descendant of a child or sibling' },
  { value: 'Parent', label: 'Parent' },
  { value: 'OtherRelative', label: 'Other relative' },
];

const personGroup = (fb: FormBuilder['nonNullable']) =>
  fb.group({
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    dateOfBirth: ['', Validators.required],
    isBlind: false,
    canBeClaimedAsDependent: false,
    isEligibleEducator: false,
    educatorExpenses: [0, [Validators.min(0), Validators.max(100_000_000)]],
    isFullTimeStudent: false,
    hasWorkValidSsn: true,
  });

const dependentGroup = (fb: FormBuilder['nonNullable']) =>
  fb.group({
    firstName: ['', Validators.required],
    lastName: [''],
    dateOfBirth: ['', Validators.required],
    relationship: ['Child' as DependentRelationship, Validators.required],
    monthsLivedWithFiler: [12, [Validators.required, Validators.min(0), Validators.max(12)]],
    hasWorkValidSsn: true,
    isFullTimeStudent: false,
    isPermanentlyDisabled: false,
    couldBeClaimedByOther: false,
    // Kept in the form so saving the household does not clear what the credits step stored.
    educationExpenses: 0,
    educationTaxFreeAssistance: 0,
    educationClaimsAotc: false,
    dependentCareExpenses: 0,
  });

type DependentGroup = ReturnType<typeof dependentGroup>;

@Component({
  selector: 'app-household-step',
  imports: [ReactiveFormsModule, NgTemplateOutlet],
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
    .count {
      margin: 0 0 8px;
      color: var(--color-text-muted);
      font-size: 0.9rem;
    }
    input[type='text'],
    input[type='date'],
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
  `,
  template: `
    <section class="card">
      <p class="count">Question {{ step() + 1 }} of {{ screens().length }}</p>
      <form [formGroup]="form" (ngSubmit)="submit()">
        @switch (screen()) {
          @case ('married') {
            <h2 class="question">Were you married on December 31, {{ store.taxReturn()?.taxYear }}?</h2>
            <p class="help">If you were, you and your spouse file one return together.</p>
            <div class="choices">
              <button type="button" [class.primary]="marriedAnswered() && married() === false" (click)="answerMarried(false)">No</button>
              <button type="button" [class.primary]="marriedAnswered() && married() === true" (click)="answerMarried(true)">Yes</button>
            </div>
          }
          @case ('you') {
            <h2 class="question">Tell us about you</h2>
            <p class="help">Use your name the way it is on your Social Security card.</p>
            <ng-container *ngTemplateOutlet="basics; context: { group: 'primary' }" />
          }
          @case ('you-more') {
            <ng-container *ngTemplateOutlet="more; context: { group: 'primary', who: 'you' }" />
          }
          @case ('spouse') {
            <h2 class="question">Tell us about your spouse</h2>
            <p class="help">Use their name the way it is on their Social Security card.</p>
            <ng-container *ngTemplateOutlet="basics; context: { group: 'spouse' }" />
          }
          @case ('spouse-more') {
            <ng-container *ngTemplateOutlet="more; context: { group: 'spouse', who: 'your spouse' }" />
          }
          @case ('kids') {
            <h2 class="question">Do you support any children or other people?</h2>
            <p class="help">
              Examples: your child, or a parent who lives with you. The IRS calls them dependents. Not sure who counts?
              Try the IRS tool
              <a href="https://www.irs.gov/help/ita/whom-may-i-claim-as-a-dependent" target="_blank" rel="noopener">Whom may I claim as a dependent?</a>
            </p>
            <div class="choices">
              <button type="button" [class.primary]="hasKids() === false" [disabled]="store.saving()" (click)="answerKids(false)">No</button>
              <button type="button" [class.primary]="hasKids() === true" (click)="answerKids(true)">Yes</button>
            </div>
          }
          @case ('dependents') {
            <h2 class="question">Who do you support?</h2>
            <p class="help">Add each person. Keep this to people who lived with you or that you pay for.</p>
            <div formArrayName="dependents">
              @for (dependent of dependents.controls; track dependent; let i = $index) {
                <div class="card" [formGroupName]="i">
                  <div class="field">
                    <label [for]="'dfirst' + i">First name</label>
                    <input [id]="'dfirst' + i" type="text" formControlName="firstName" />
                  </div>
                  <div class="field">
                    <label [for]="'dlast' + i">Last name</label>
                    <input [id]="'dlast' + i" type="text" formControlName="lastName" />
                  </div>
                  <div class="field">
                    <label [for]="'ddob' + i">Date of birth</label>
                    <input [id]="'ddob' + i" type="date" formControlName="dateOfBirth" />
                  </div>
                  <div class="field">
                    <label [for]="'drel' + i">Who is this to you?</label>
                    <select [id]="'drel' + i" formControlName="relationship">
                      @for (r of relationships; track r.value) {
                        <option [value]="r.value">{{ r.label }}</option>
                      }
                    </select>
                  </div>
                  <div class="field">
                    <label [for]="'dmonths' + i">How many months did they live with you in {{ store.taxReturn()?.taxYear }}?</label>
                    <input [id]="'dmonths' + i" type="number" inputmode="numeric" min="0" max="12" formControlName="monthsLivedWithFiler" />
                    <span class="hint">7 or more months counts as more than half the year.</span>
                  </div>
                  <div class="field">
                    <label><input type="checkbox" formControlName="hasWorkValidSsn" /> They have a Social Security number that is valid for work</label>
                  </div>
                  <div class="field">
                    <label><input type="checkbox" formControlName="isFullTimeStudent" /> Full-time student for at least 5 months</label>
                  </div>
                  <div class="field">
                    <label><input type="checkbox" formControlName="isPermanentlyDisabled" /> Permanently and totally disabled</label>
                  </div>
                  <div class="field">
                    <label><input type="checkbox" formControlName="couldBeClaimedByOther" /> Someone else could also claim them, for example a parent in the same home</label>
                    <span class="hint">We may not be able to file the Earned Income Credit if this is checked.</span>
                  </div>
                  <button type="button" class="danger" (click)="removeDependent(i)">Remove this person</button>
                </div>
              }
            </div>
            <button type="button" (click)="addDependent()">Add {{ dependents.length > 0 ? 'another person' : 'a person' }}</button>
          }
          @case ('home') {
            <h2 class="question">Two more questions</h2>
            <p class="help">These can lower your tax if they fit you.</p>
            <div class="field">
              <label><input type="checkbox" formControlName="paidMoreThanHalf" /> I paid more than half the cost of keeping up my home</label>
              <span class="hint">Rent or mortgage, utilities, food. This makes you Head of household.</span>
            </div>
            <div class="field">
              <label for="spouseDied">Did your spouse die in {{ deathYears()[0] }} or {{ deathYears()[1] }}?</label>
              <select id="spouseDied" formControlName="spouseDiedYear">
                <option value="">No</option>
                @for (year of deathYears(); track year) {
                  <option [value]="year">Yes, in {{ year }}</option>
                }
              </select>
              <span class="hint">If a child lived with you all year, you can file as a qualifying surviving spouse.</span>
            </div>
          }
        }

        <div class="nav">
          <button type="button" (click)="back()">Back</button>
          @if (screen() !== 'married' && screen() !== 'kids') {
            <button class="primary" type="submit" [disabled]="!canContinue() || store.saving()">
              {{ isLast() ? 'Save and continue' : 'Continue' }}
            </button>
          }
        </div>
      <ng-template #basics let-group="group">
        <div [formGroupName]="group">
          <div class="field">
            <label [for]="group + 'first'">First name</label>
            <input [id]="group + 'first'" type="text" formControlName="firstName" autocomplete="given-name" />
          </div>
          <div class="field">
            <label [for]="group + 'last'">Last name</label>
            <input [id]="group + 'last'" type="text" formControlName="lastName" autocomplete="family-name" />
          </div>
          <div class="field">
            <label [for]="group + 'dob'">Date of birth</label>
            <input [id]="group + 'dob'" type="date" formControlName="dateOfBirth" />
          </div>
        </div>
      </ng-template>

      <ng-template #more let-group="group" let-who="who">
        <div [formGroupName]="group">
          <h2 class="question">Does any of this fit {{ who }}?</h2>
          <p class="help">Check what fits. Most people check nothing here.</p>
          <div class="field">
            <label><input type="checkbox" formControlName="isBlind" /> Legally blind</label>
          </div>
          <div class="field">
            <label><input type="checkbox" formControlName="canBeClaimedAsDependent" /> Someone else can claim this person on their taxes</label>
            <span class="hint">For example a student whose parents claim them.</span>
          </div>
          <div class="field">
            <label><input type="checkbox" formControlName="isFullTimeStudent" /> Full-time student for at least 5 months of the year</label>
          </div>
          <div class="field">
            <label><input type="checkbox" formControlName="isEligibleEducator" /> Works in a school (teacher, aide, counselor or principal) for at least 900 hours</label>
          </div>
          @if (educator(group)) {
            <div class="field">
              <label [for]="group + 'educator'">Classroom supplies you paid for and were not paid back</label>
              <input [id]="group + 'educator'" type="number" inputmode="decimal" min="0" step="1" formControlName="educatorExpenses" />
              <span class="hint">Up to $350 per person is deducted.</span>
            </div>
          }
          <h3>Social Security number</h3>
          <div class="field">
            <label><input type="checkbox" formControlName="hasWorkValidSsn" /> I have a Social Security number that is valid for work</label>
            <span class="hint">Keep this checked unless your card says "not valid for employment".</span>
          </div>
        </div>
      </ng-template>
      </form>
    </section>
  `,
})
export class HouseholdStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly relationships = relationships;

  private readonly destroyRef = inject(DestroyRef);

  protected readonly form = this.fb.group({
    married: false,
    paidMoreThanHalf: false,
    spouseDiedYear: '',
    primary: personGroup(this.fb),
    spouse: personGroup(this.fb),
    dependents: new FormArray<DependentGroup>([]),
  });

  protected deathYears(): number[] {
    const year = this.store.taxReturn()?.taxYear ?? new Date().getFullYear();
    return [year - 2, year - 1];
  }

  protected get dependents() {
    return this.form.controls.dependents;
  }

  protected readonly married = toSignal(this.form.controls.married.valueChanges, {
    initialValue: false,
  });

  protected readonly step = signal(0);
  /** Null until the filer answers the "support anyone?" question; true when dependents were already saved. */
  protected readonly hasKids = signal<boolean | null>(null);
  protected readonly depCount = signal(0);
  protected readonly marriedAnswered = signal(false);
  private readonly value = toSignal(
    this.form.valueChanges.pipe(startWith(null), takeUntilDestroyed(this.destroyRef)),
  );

  protected readonly screens = computed(() =>
    householdScreens(this.married() === true, this.hasKids() === true, this.depCount()),
  );
  protected readonly screen = computed<HouseholdScreen>(
    () => this.screens()[Math.min(this.step(), this.screens().length - 1)],
  );
  protected readonly isLast = computed(() => this.step() >= this.screens().length - 1);

  /** The Continue button is on only when the fields on this screen are filled in. */
  protected readonly canContinue = computed(() => {
    this.value();
    const f = this.form.controls;
    const person = (g: typeof f.primary) =>
      g.controls.firstName.valid && g.controls.lastName.valid && g.controls.dateOfBirth.valid;
    switch (this.screen()) {
      case 'you':
        return person(f.primary);
      case 'spouse':
        return person(f.spouse);
      case 'you-more':
        return f.primary.controls.educatorExpenses.valid;
      case 'spouse-more':
        return f.spouse.controls.educatorExpenses.valid;
      case 'dependents':
        return this.dependents.length > 0 && this.dependents.valid;
      default:
        return true;
    }
  });

  constructor() {
    const saved = this.store.taxReturn();
    if (saved && saved.filers.length > 0) {
      const primary = saved.filers.find((f) => f.role === 'Primary');
      const spouse = saved.filers.find((f) => f.role === 'Spouse');
      this.form.patchValue({
        married: saved.filingStatus === 'MarriedFilingJointly',
        paidMoreThanHalf: saved.filingStatus === 'HeadOfHousehold',
        spouseDiedYear: saved.spouseYearOfDeath ? String(saved.spouseYearOfDeath) : '',
        primary: primary
          ? {
              firstName: primary.firstName,
              lastName: primary.lastName,
              dateOfBirth: primary.dateOfBirth,
              isBlind: primary.isBlind,
              canBeClaimedAsDependent: primary.canBeClaimedAsDependent,
              isEligibleEducator: primary.isEligibleEducator,
              educatorExpenses: primary.educatorExpenses,
              isFullTimeStudent: primary.isFullTimeStudent,
              hasWorkValidSsn: primary.hasWorkValidSsn,
            }
          : {},
        spouse: spouse
          ? {
              firstName: spouse.firstName,
              lastName: spouse.lastName,
              dateOfBirth: spouse.dateOfBirth,
              isBlind: spouse.isBlind,
              canBeClaimedAsDependent: spouse.canBeClaimedAsDependent,
              isEligibleEducator: spouse.isEligibleEducator,
              educatorExpenses: spouse.educatorExpenses,
              isFullTimeStudent: spouse.isFullTimeStudent,
              hasWorkValidSsn: spouse.hasWorkValidSsn,
            }
          : {},
      });
      for (const d of saved.dependents) {
        const group = dependentGroup(this.fb);
        group.patchValue({ ...d, lastName: d.lastName ?? '' });
        this.dependents.push(group);
      }
      this.marriedAnswered.set(true);
      this.depCount.set(saved.dependents.length);
      if (saved.dependents.length > 0) this.hasKids.set(true);
    }
    // The spouse group only needs to be valid on a joint return.
    this.form.controls.married.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((married) => {
        if (married) this.form.controls.spouse.enable();
        else this.form.controls.spouse.disable();
      });
    if (!this.form.controls.married.value) this.form.controls.spouse.disable();
  }

  protected educator(group: string): boolean {
    const person = group === 'spouse' ? this.form.controls.spouse : this.form.controls.primary;
    return person.controls.isEligibleEducator.value;
  }

  protected addDependent(): void {
    this.dependents.push(dependentGroup(this.fb));
    this.depCount.set(this.dependents.length);
  }
  protected removeDependent(index: number): void {
    this.dependents.removeAt(index);
    this.depCount.set(this.dependents.length);
  }

  protected answerMarried(yes: boolean): void {
    this.form.controls.married.setValue(yes);
    this.marriedAnswered.set(true);
    this.goNext();
  }

  protected async answerKids(yes: boolean): Promise<void> {
    this.hasKids.set(yes);
    if (yes) {
      if (this.dependents.length === 0) this.addDependent();
      this.goNext();
      return;
    }
    this.dependents.clear();
    this.depCount.set(0);
    this.form.patchValue({ paidMoreThanHalf: false, spouseDiedYear: '' });
    await this.next();
  }

  private goNext(): void {
    this.step.update((i) => Math.min(i + 1, this.screens().length - 1));
  }

  protected back(): void {
    if (this.step() > 0) this.step.update((i) => i - 1);
    else void this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'fit']);
  }

  /** Enter or the Continue button: next question, or save on the last one. */
  protected async submit(): Promise<void> {
    if (!this.canContinue()) return;
    if (this.screen() === 'married' || this.screen() === 'kids') return;
    if (this.isLast()) await this.next();
    else this.goNext();
  }

  protected async next(): Promise<void> {
    const value = this.form.getRawValue();
    const spouseYearOfDeath = value.spouseDiedYear ? Number(value.spouseDiedYear) : null;
    const status = deriveFilingStatus(
      value.married,
      value.dependents.length,
      value.paidMoreThanHalf,
      spouseYearOfDeath,
    );
    const taxReturn = this.store.taxReturn()!;
    const existing = (role: 'Primary' | 'Spouse') => taxReturn.filers.find((f) => f.role === role);

    const toFiler = (role: 'Primary' | 'Spouse', p: typeof value.primary): FilerWrite => ({
      role,
      firstName: p.firstName,
      lastName: p.lastName,
      dateOfBirth: p.dateOfBirth,
      isBlind: p.isBlind,
      canBeClaimedAsDependent: p.canBeClaimedAsDependent,
      isEligibleEducator: p.isEligibleEducator,
      educatorExpenses: p.isEligibleEducator ? p.educatorExpenses : 0,
      isFullTimeStudent: p.isFullTimeStudent,
      hasWorkValidSsn: p.hasWorkValidSsn,
      traditionalIraContribution: existing(role)?.traditionalIraContribution ?? 0,
      rothIraContribution: existing(role)?.rothIraContribution ?? 0,
      retirementDistributionsTestingPeriod: existing(role)?.retirementDistributionsTestingPeriod ?? 0,
      educationExpenses: existing(role)?.educationExpenses ?? 0,
      educationTaxFreeAssistance: existing(role)?.educationTaxFreeAssistance ?? 0,
      educationClaimsAotc: existing(role)?.educationClaimsAotc ?? false,
      hsa: existing(role)?.hsa ?? null,
      occupation: existing(role)?.occupation ?? null,
      ssn: null,
    });
    const filers = [
      toFiler('Primary', value.primary),
      ...(value.married ? [toFiler('Spouse', value.spouse)] : []),
    ];
    const dependents: DependentWrite[] = value.dependents.map((d) => ({ ...d, ssn: null }));

    if (await this.store.saveHousehold(status, filers, dependents, status === 'QualifyingSurvivingSpouse' ? spouseYearOfDeath : null))
      await this.router.navigate(['/return', taxReturn.taxReturnId, 'status']);
  }
}
