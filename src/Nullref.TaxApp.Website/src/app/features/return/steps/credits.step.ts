import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { FilerRole } from '@core/api/api.types';
import { EducationEntry, ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { YesNo } from '@shared/components/yes-no.component';
import { qualifiesForCare, turnedThirteen } from './credits-checks';

const money = [Validators.required, Validators.min(0), Validators.max(100_000_000)];

/** Child care expenses (Form 2441) and college costs (Form 8863), for the people on the return. */
@Component({
  selector: 'app-credits-step',
  imports: [ReactiveFormsModule, StepActions, YesNo],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>School and child care</h2>

      <app-yes-no
        id="collegeq"
        question="Did anyone on this return pay for college?"
        help="Look for Form 1098-T from the school."
        [value]="college()"
        (answer)="college.set($event)"
      />
      @if (college()) {
        @for (person of people(); track person.key) {
          <div class="person" [formGroup]="person.form">
            <h3>{{ person.name }}</h3>
            <div class="field">
              <label [for]="person.key + 'exp'">Tuition and fees you paid</label>
              <input [id]="person.key + 'exp'" type="number" inputmode="numeric" min="0" step="1" formControlName="expenses" />
              <span class="hint">Put 0 if none.</span>
            </div>
            <div class="field">
              <label [for]="person.key + 'aid'">Grants or scholarships that paid for it</label>
              <input [id]="person.key + 'aid'" type="number" inputmode="numeric" min="0" step="1" formControlName="assistance" />
              <span class="hint">Put 0 if none.</span>
            </div>
            <div class="field">
              <label class="check"
                ><input type="checkbox" formControlName="claimsAotc" /> This is the first 4 years of college</label
              >
              <span class="hint">Leave it empty if you are not sure.</span>
            </div>
          </div>
        }
        @for (dep of dependents(); track dep.id) {
          <div class="person" [formGroup]="dep.form">
            <h3>{{ dep.name }}</h3>
            <div class="field">
              <label [for]="dep.id + 'exp'">Tuition and fees paid</label>
              <input [id]="dep.id + 'exp'" type="number" inputmode="numeric" min="0" step="1" formControlName="expenses" />
              <span class="hint">Put 0 if none.</span>
            </div>
            <div class="field">
              <label [for]="dep.id + 'aid'">Grants or scholarships that paid for it</label>
              <input [id]="dep.id + 'aid'" type="number" inputmode="numeric" min="0" step="1" formControlName="assistance" />
              <span class="hint">Put 0 if none.</span>
            </div>
            <div class="field">
              <label class="check"
                ><input type="checkbox" formControlName="claimsAotc" /> This is the first 4 years of college</label
              >
            </div>
          </div>
        }
      }

      @if (careKids().length > 0) {
        <app-yes-no
          id="careq"
          question="Did you pay someone to watch your child so you could work?"
          help="Day care, a babysitter or day camp."
          [value]="care()"
          (answer)="care.set($event)"
        />
        @if (care()) {
          @for (dep of careKids(); track dep.id) {
            <div class="person" [formGroup]="dep.form">
              <div class="field">
                <label [for]="dep.id + 'care'">How much did you pay for {{ dep.name }}?</label>
                <input [id]="dep.id + 'care'" type="number" inputmode="numeric" min="0" step="1" formControlName="care" />
              </div>
              @if (dep.thirteen) {
                <div class="banner">
                  {{ dep.name }} turned 13 this year. We can't split the year, so put 0 here.
                </div>
              }
            </div>
          }
        }
      }
      <app-step-actions [back]="['../savings']" [disabled]="invalid() || store.saving()" (next)="next()" />
    </section>
  `,
})
export class CreditsStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly people = computed(() =>
    (this.store.taxReturn()?.filers ?? []).map((f) => ({
      key: f.role,
      role: f.role,
      name: f.firstName || (f.role === 'Primary' ? 'You' : 'Your spouse'),
      form: this.fb.group({
        expenses: [f.educationExpenses, money],
        assistance: [f.educationTaxFreeAssistance, money],
        claimsAotc: f.educationClaimsAotc,
      }),
    })),
  );

  protected readonly dependents = computed(() => {
    const taxReturn = this.store.taxReturn();
    return (taxReturn?.dependents ?? []).map((d) => ({
      id: d.dependentId,
      name: d.firstName,
      care: qualifiesForCare(d, taxReturn!.taxYear),
      thirteen: turnedThirteen(d, taxReturn!.taxYear),
      form: this.fb.group({
        care: [d.dependentCareExpenses, money],
        expenses: [d.educationExpenses, money],
        assistance: [d.educationTaxFreeAssistance, money],
        claimsAotc: d.educationClaimsAotc,
      }),
    }));
  });

  protected readonly careKids = computed(() => this.dependents().filter((d) => d.care));
  protected readonly college = signal<boolean | null>(
    this.hasCollege() ? true : null,
  );
  protected readonly care = signal<boolean | null>(
    this.dependents().some((d) => d.care && d.form.controls.care.value > 0) ? true : null,
  );

  private hasCollege(): boolean {
    const forms = [...this.people().map((p) => p.form), ...this.dependents().map((d) => d.form)];
    return forms.some((f) => f.controls.expenses.value > 0 || f.controls.assistance.value > 0);
  }

  protected invalid(): boolean {
    return (
      this.college() === null ||
      (this.careKids().length > 0 && this.care() === null) ||
      this.people().some((p) => p.form.invalid) ||
      this.dependents().some((d) => d.form.invalid)
    );
  }

  protected async next(): Promise<void> {
    const filers: Partial<Record<FilerRole, EducationEntry>> = {};
    for (const p of this.people()) {
      const v = p.form.getRawValue();
      filers[p.role] = this.college()
        ? { expenses: v.expenses, assistance: v.assistance, claimsAotc: v.claimsAotc }
        : { expenses: 0, assistance: 0, claimsAotc: false };
    }
    const dependents: Record<string, EducationEntry & { care: number }> = {};
    for (const d of this.dependents()) {
      const v = d.form.getRawValue();
      dependents[d.id] = this.college()
        ? { expenses: v.expenses, assistance: v.assistance, claimsAotc: v.claimsAotc, care: d.care && this.care() ? v.care : 0 }
        : { expenses: 0, assistance: 0, claimsAotc: false, care: d.care && this.care() ? v.care : 0 };
    }
    if (await this.store.saveCredits(filers, dependents))
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'extras']);
  }
}
