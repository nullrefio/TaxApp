import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { FilerRole, HsaCoverage, HsaWrite } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { YesNo } from '@shared/components/yes-no.component';
import { formatDollars } from '@shared/utilities/money';
import { hsaFromForm, hsaWarnings } from './hsa-checks';

const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const money = () => [Validators.required, Validators.min(0), Validators.max(100_000_000)];

type Plan = 'SelfOnly' | 'Family' | 'Changed';
type Kind = 'has' | 'plan' | 'own' | 'out' | 'split';
interface Screen {
  kind: Kind;
  person: number;
}

/** Health savings account (Form 8889), asked one small question at a time for each person who has one. */
@Component({
  selector: 'app-hsa-step',
  imports: [ReactiveFormsModule, RouterLink, YesNo],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .count {
      margin: 0 0 8px;
      color: var(--color-text-muted);
      font-size: 0.9rem;
    }
    .q {
      font-size: 1.5rem;
      margin: 0 0 8px;
    }
    .choices {
      display: grid;
      gap: 12px;
      margin: 16px 0;
    }
    .choices button {
      min-height: 56px;
      font-size: 1.1rem;
    }
    .months {
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 8px;
    }
  `,
  template: `
    @if (current(); as screen) {
      @let p = people()[screen.person];
      <section class="card" [formGroup]="p.form">
        <p class="count">Part {{ step() + 1 }} of {{ screens().length }}</p>
        @switch (screen.kind) {
          @case ('has') {
            <h2 class="q">{{ p.name }}: health savings account</h2>
            <app-yes-no
              id="hasq"
              question="Does {{ p.name }} have a health savings account (HSA)?"
              help="An HSA is a bank account for medical bills. It comes with a high-deductible health plan."
              [value]="p.has()"
              (answer)="p.has.set($event)"
            />
          }
          @case ('plan') {
            <h2 class="q">Which health plan did {{ p.name }} have?</h2>
            @if (p.employer > 0) {
              <p class="muted">Your W-2 shows {{ dollars(p.employer) }} your job put in your HSA (code W).</p>
            }
            <p class="muted">Look at Form 1095 or ask your insurer. Plan for the whole year:</p>
            <div class="choices">
              <button type="button" [class.primary]="p.plan() === 'SelfOnly'" (click)="choosePlan(p, 'SelfOnly')">
                Just me
              </button>
              <button type="button" [class.primary]="p.plan() === 'Family'" (click)="choosePlan(p, 'Family')">
                Me and my family
              </button>
              <button type="button" [class.primary]="p.plan() === 'Changed'" (click)="choosePlan(p, 'Changed')">
                It changed during the year
              </button>
            </div>
            @if (p.plan() === 'Changed') {
              <p class="muted">Pick the plan for each month.</p>
              <div class="months" formArrayName="months">
                @for (control of p.form.controls.months.controls; track $index) {
                  <label
                    >{{ monthNames[$index] }}
                    <select [formControlName]="$index">
                      <option value="None">No plan</option>
                      <option value="SelfOnly">Just me</option>
                      <option value="Family">Me and family</option>
                    </select></label
                  >
                }
              </div>
            }
          }
          @case ('own') {
            <h2 class="q">{{ p.name }}: your own deposits</h2>
            <app-yes-no
              id="ownq"
              question="Did you put your own money in the HSA?"
              help="Only money you put in yourself, not from your paycheck."
              [value]="p.own()"
              (answer)="p.own.set($event)"
            />
            @if (p.own()) {
              <div class="field">
                <label [for]="'personal' + screen.person">How much did you put in?</label>
                <input [id]="'personal' + screen.person" type="number" inputmode="numeric" min="0" step="1" formControlName="personal" />
                <span class="hint">Do not count the money your job put in.</span>
              </div>
              @for (warning of p.warnings(); track warning) {
                <div class="banner">
                  This is the same as the amount from your job. We already count that. Only type what you put in yourself.
                </div>
              }
            }
          }
          @case ('out') {
            <h2 class="q">{{ p.name }}: money taken out</h2>
            <app-yes-no
              id="outq"
              question="Did you take money out of the HSA?"
              help="Look for Form 1099-SA."
              [value]="p.out()"
              (answer)="p.out.set($event)"
            />
            @if (p.out()) {
              <div class="field">
                <label [for]="'dist' + screen.person">How much did you take out? (box 1)</label>
                <input [id]="'dist' + screen.person" type="number" inputmode="numeric" min="0" step="1" formControlName="distributions" />
              </div>
              <div class="field">
                <label [for]="'exp' + screen.person">How much of it paid for medical bills?</label>
                <input [id]="'exp' + screen.person" type="number" inputmode="numeric" min="0" step="1" formControlName="expenses" />
                <span class="hint">Money not used for medical bills is taxed.</span>
              </div>
              @if (p.form.controls.expenses.value < p.form.controls.distributions.value) {
                <div class="field">
                  <label class="check"><input type="checkbox" formControlName="disabled" /> I am disabled</label>
                </div>
              }
            }
          }
          @case ('split') {
            <h2 class="q">You both have an HSA</h2>
            <app-yes-no
              id="splitq"
              question="Split the family limit equally between you?"
              help="Say Yes if you are not sure."
              [value]="splitEqual()"
              (answer)="splitEqual.set($event)"
            />
            @if (splitEqual() === false) {
              <div class="field">
                <label for="share0">What share is {{ people()[0].name }}'s? (0 to 1)</label>
                <input id="share0" type="number" inputmode="decimal" min="0" max="1" step="0.05" [formControl]="share0" />
                <span class="hint">0.25 means a quarter. The rest goes to {{ people()[1].name }}.</span>
              </div>
            }
          }
        }
        @if (store.problem()) {
          <div class="banner error" role="alert">We could not save. Read the message above.</div>
        }
        <div class="actions">
          @if (step() === 0) {
            <a routerLink="../income">Back</a>
          } @else {
            <button type="button" (click)="back()">Back</button>
          }
          <button class="primary" type="button" [disabled]="!screenOk(screen) || store.saving()" (click)="next()">
            {{ isLast() ? 'Save and go on' : 'Next' }}
          </button>
        </div>
      </section>
    }
  `,
})
export class HsaStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;
  protected readonly monthNames = months;
  protected readonly dollars = formatDollars;
  protected readonly step = signal(0);
  protected readonly splitEqual = signal<boolean | null>(null);
  protected readonly share0 = new FormControl(0.5, {
    nonNullable: true,
    validators: [Validators.required, Validators.min(0), Validators.max(1)],
  });

  protected readonly people = computed(() => {
    const taxReturn = this.store.taxReturn();
    if (!taxReturn) return [];
    return taxReturn.filers.map((filer) => {
      const hsa = filer.hsa;
      const employer = taxReturn.w2s
        .filter((w) => w.filerRole === filer.role)
        .flatMap((w) => w.box12Entries)
        .filter((e) => e.code === 'W')
        .reduce((sum, e) => sum + e.amount, 0);
      const form = this.fb.group({
        months: new FormArray(
          Array.from(
            { length: 12 },
            (_, i) => new FormControl<HsaCoverage>(hsa?.monthlyCoverage[i] ?? 'None', { nonNullable: true }),
          ),
        ),
        personal: [hsa?.personalContributions ?? 0, money()],
        distributions: [hsa?.distributions ?? 0, money()],
        expenses: [hsa?.qualifiedExpensesPaid ?? 0, money()],
        disabled: [hsa?.isDisabled ?? false],
      });
      const covered = hsa?.monthlyCoverage ?? [];
      const plan: Plan | null =
        !hsa || covered.every((m) => m === 'None')
          ? null
          : covered.every((m) => m === covered[0])
            ? (covered[0] as Plan)
            : 'Changed';
      const warnings = () => hsaWarnings(form.controls.personal.value, employer);
      return {
        role: filer.role as FilerRole,
        name: `${filer.firstName} ${filer.lastName}`.trim() || (filer.role === 'Primary' ? 'You' : 'Your spouse'),
        form,
        employer,
        warnings,
        has: signal<boolean | null>(hsa || employer > 0 ? true : null),
        plan: signal<Plan | null>(plan),
        own: signal<boolean | null>(hsa ? hsa.personalContributions > 0 : null),
        out: signal<boolean | null>(hsa ? hsa.distributions > 0 : null),
      };
    });
  });

  protected readonly bothHaveHsa = computed(() => {
    const p = this.people();
    return p.length === 2 && p.every((x) => x.has() === true);
  });

  protected readonly screens = computed<Screen[]>(() => {
    const list: Screen[] = [];
    this.people().forEach((p, person) => {
      if (p.employer === 0) list.push({ kind: 'has', person });
      if (p.has() === false) return;
      list.push({ kind: 'plan', person }, { kind: 'own', person }, { kind: 'out', person });
    });
    if (this.bothHaveHsa()) list.push({ kind: 'split', person: 0 });
    return list;
  });

  protected readonly current = computed(() => this.screens()[Math.min(this.step(), this.screens().length - 1)]);
  protected isLast(): boolean {
    return this.step() >= this.screens().length - 1;
  }

  protected choosePlan(p: ReturnType<HsaStep['people']>[number], plan: Plan): void {
    p.plan.set(plan);
    if (plan !== 'Changed') p.form.controls.months.setValue(Array(12).fill(plan));
  }

  protected screenOk(screen: Screen): boolean {
    const p = this.people()[screen.person];
    const c = p.form.controls;
    switch (screen.kind) {
      case 'has':
        return p.has() !== null;
      case 'plan':
        return p.plan() !== null && (p.plan() !== 'Changed' || c.months.value.some((m) => m !== 'None'));
      case 'own':
        return p.own() !== null && (!p.own() || c.personal.valid);
      case 'out':
        return p.out() !== null && (!p.out() || (c.distributions.valid && c.expenses.valid));
      case 'split':
        return this.splitEqual() !== null && (this.splitEqual() === true || this.share0.valid);
    }
  }

  protected back(): void {
    this.step.update((s) => Math.max(0, s - 1));
  }

  protected async next(): Promise<void> {
    if (!this.isLast()) {
      this.step.update((s) => s + 1);
      return;
    }
    const share = this.splitEqual() === false ? this.share0.value : 0.5;
    const byRole: Partial<Record<FilerRole, HsaWrite | null>> = {};
    this.people().forEach((p, index) => {
      if (p.has() === false) {
        byRole[p.role] = null;
        return;
      }
      const v = p.form.getRawValue();
      const out = p.out() === true;
      byRole[p.role] = hsaFromForm({
        months: v.months,
        personal: p.own() ? v.personal : 0,
        distributions: out ? v.distributions : 0,
        expenses: out ? v.expenses : 0,
        disabled: out && v.expenses < v.distributions ? v.disabled : false,
        share: this.bothHaveHsa() ? (index === 0 ? share : 1 - share) : 0.5,
      });
    });
    if (await this.store.saveHsa(byRole))
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'savings']);
  }
}
