import { NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormArray, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import {
  DependentRelationship,
  DependentWrite,
  FilerWrite,
  FilingStatus,
} from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';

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
  imports: [ReactiveFormsModule, NgTemplateOutlet, StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <form [formGroup]="form">
      <section class="card">
        <h2>Household</h2>
        <div class="field">
          <label
            ><input type="checkbox" role="switch" formControlName="married" /> I was married on December 31,
            {{ store.taxReturn()?.taxYear }} and we are filing jointly</label
          >
        </div>
      </section>

      <section class="card">
        <h3>{{ married() ? 'You' : 'Your details' }}</h3>
        <ng-container *ngTemplateOutlet="person; context: { group: 'primary' }" />
      </section>

      @if (married()) {
        <section class="card">
          <h3>Your spouse</h3>
          <ng-container *ngTemplateOutlet="person; context: { group: 'spouse' }" />
        </section>
      }

      <section class="card">
        <h3>Dependents</h3>
        <p class="muted">
          Not sure who counts? Use the IRS tool
          <a
            href="https://www.irs.gov/help/ita/whom-may-i-claim-as-a-dependent"
            target="_blank"
            rel="noopener"
            >Whom may I claim as a dependent?</a
          >
        </p>
        <div formArrayName="dependents">
          @for (dependent of dependents.controls; track dependent; let i = $index) {
            <div class="card" [formGroupName]="i">
              <div class="row">
                <div class="field">
                  <label [for]="'dfirst' + i">First name</label
                  ><input [id]="'dfirst' + i" formControlName="firstName" />
                </div>
                <div class="field">
                  <label [for]="'dlast' + i">Last name</label
                  ><input [id]="'dlast' + i" formControlName="lastName" />
                </div>
                <div class="field">
                  <label [for]="'ddob' + i">Date of birth</label
                  ><input [id]="'ddob' + i" type="date" formControlName="dateOfBirth" />
                </div>
              </div>
              <div class="row">
                <div class="field">
                  <label [for]="'drel' + i">Relationship</label>
                  <select [id]="'drel' + i" formControlName="relationship">
                    @for (r of relationships; track r.value) {
                      <option [value]="r.value">{{ r.label }}</option>
                    }
                  </select>
                </div>
                <div class="field">
                  <label [for]="'dmonths' + i"
                    >Months lived with you in {{ store.taxReturn()?.taxYear }}</label
                  >
                  <input
                    [id]="'dmonths' + i"
                    type="number"
                    min="0"
                    max="12"
                    formControlName="monthsLivedWithFiler"
                  />
                  <span class="hint">More than half the year is 7 or more months.</span>
                </div>
              </div>
              <div class="field">
                <label
                  ><input type="checkbox" role="switch" formControlName="hasWorkValidSsn" /> Has a Social Security
                  number valid for work</label
                >
              </div>
              <div class="field">
                <label
                  ><input type="checkbox" role="switch" formControlName="isFullTimeStudent" /> Full-time
                  student for at least five months</label
                >
              </div>
              <div class="field">
                <label
                  ><input type="checkbox" role="switch" formControlName="isPermanentlyDisabled" /> Permanently
                  and totally disabled</label
                >
              </div>
              <div class="field">
                <label
                  ><input type="checkbox" role="switch" formControlName="couldBeClaimedByOther" /> Someone else
                  could also claim this child, for example a parent who lives in the same home</label
                >
                <span class="hint">The Earned Income Credit tie-breaker rules are not supported here.</span>
              </div>
              <button type="button" class="danger" (click)="removeDependent(i)">
                Remove dependent
              </button>
            </div>
          }
        </div>
        <button type="button" (click)="addDependent()">Add a dependent</button>

        @if (!married() && dependents.length > 0) {
          <div class="field">
            <label for="spouseDied">Did your spouse die in {{ deathYears()[0] }} or {{ deathYears()[1] }}?</label>
            <select id="spouseDied" formControlName="spouseDiedYear">
              <option value="">No</option>
              @for (year of deathYears(); track year) {
                <option [value]="year">Yes, in {{ year }}</option>
              }
            </select>
            <span class="hint"
              >With a dependent child who lived with you all year and whose home you paid for, you can file as a
              qualifying surviving spouse.</span
            >
          </div>
          <div class="field">
            <label
              ><input type="checkbox" role="switch" formControlName="paidMoreThanHalf" /> I paid more than half
              the cost of keeping up my home</label
            >
            <span class="hint"
              >Yes makes you Head of household when you are unmarried with a dependent.</span
            >
          </div>
        }
      </section>

      <app-step-actions
        [back]="['../fit']"
        [disabled]="form.invalid || store.saving()"
        (next)="next()"
      />
    </form>

    <ng-template #person let-group="group">
      <div [formGroupName]="group">
        <div class="row">
          <div class="field">
            <label [for]="group + 'first'">First name</label
            ><input [id]="group + 'first'" formControlName="firstName" autocomplete="given-name" />
          </div>
          <div class="field">
            <label [for]="group + 'last'">Last name</label
            ><input [id]="group + 'last'" formControlName="lastName" autocomplete="family-name" />
          </div>
          <div class="field">
            <label [for]="group + 'dob'">Date of birth</label
            ><input [id]="group + 'dob'" type="date" formControlName="dateOfBirth" />
          </div>
        </div>
        <div class="field">
          <label><input type="checkbox" role="switch" formControlName="isBlind" /> Legally blind</label>
        </div>
        <div class="field">
          <label
            ><input type="checkbox" role="switch" formControlName="canBeClaimedAsDependent" />
            Someone else can claim this person as a dependent</label
          >
          <span class="hint">For example a student or teenager whose parents claim them. Allowed when filing as single.</span>
        </div>
        <div class="field">
          <label
            ><input type="checkbox" role="switch" formControlName="isEligibleEducator" />
            K-12 teacher, instructor, counselor, principal or aide for at least 900 hours</label
          >
        </div>
        @if (educator(group)) {
          <div class="field">
            <label [for]="group + 'educator'">Classroom expenses you paid and were not repaid for</label>
            <input [id]="group + 'educator'" type="number" min="0" step="1" formControlName="educatorExpenses" />
            <span class="hint">Up to $350 per educator is deducted.</span>
          </div>
        }
        <div class="field">
          <label
            ><input type="checkbox" role="switch" formControlName="isFullTimeStudent" /> Full-time student
            for at least five months of the year</label
          >
        </div>
        <div class="field">
          <label
            ><input type="checkbox" role="switch" formControlName="hasWorkValidSsn" /> Has a Social Security
            number valid for work</label
          >
          <span class="hint">The Earned Income Credit needs this for everyone on the return.</span>
        </div>
      </div>
    </ng-template>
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
  }
  protected removeDependent(index: number): void {
    this.dependents.removeAt(index);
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
