import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { formatDollars } from '@shared/utilities/money';

@Component({
  selector: 'app-extras-step',
  imports: [ReactiveFormsModule, StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>Extras</h2>
      <form [formGroup]="form">
        <div class="field">
          <label for="gifts">Cash gifts to charity in {{ store.taxReturn()?.taxYear }}</label>
          <input id="gifts" type="number" min="0" step="1" formControlName="gifts" />
          <span class="hint"
            >Only cash gifts to qualified charities count. The deduction is capped at
            {{ money(cap()) }}.</span
          >
          @if (over()) {
            <span class="hint">Only the first {{ money(cap()) }} will be deducted.</span>
          }
        </div>
        <div class="field">
          <label for="estimated">Estimated tax payments and last year's refund applied to {{ store.taxReturn()?.taxYear }}</label>
          <input id="estimated" type="number" min="0" step="1" formControlName="estimated" />
          <span class="hint"
            >Add up quarterly payments to the IRS and any overpayment from last year you asked to apply
            to this year. Leave at 0 if there were none. This wizard does not work out the
            underpayment penalty (Form 2210); the IRS can calculate it and send a bill.</span
          >
        </div>
        <div class="field">
          <label for="stCarry">Short-term capital loss carried over from last year</label>
          <input id="stCarry" type="number" min="0" step="1" formControlName="shortCarry" />
          <span class="hint"
            >From last year's Capital Loss Carryover Worksheet. Leave at 0 if you had none. Enter it as a
            positive number.</span
          >
        </div>
        <div class="field">
          <label for="ltCarry">Long-term capital loss carried over from last year</label>
          <input id="ltCarry" type="number" min="0" step="1" formControlName="longCarry" />
        </div>
      </form>
      @if (hasTips()) {
        <div class="banner">
          Your W-2 shows box 12 code TP (qualified tips). The tips deduction needs the box 14b
          occupation code on that W-2.
        </div>
      }
      @if (hasOvertime()) {
        <div class="banner">
          Your W-2 shows box 12 code TT (qualified overtime). It is used for the overtime deduction
          on Schedule 1-A.
        </div>
      }
      <app-step-actions
        [back]="['../credits']"
        [disabled]="form.invalid || store.saving()"
        (next)="next()"
      />
    </section>
  `,
})
export class ExtrasStep {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  protected readonly money = formatDollars;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    gifts: [
      this.store.taxReturn()?.charitableCashGifts ?? 0,
      [Validators.required, Validators.min(0), Validators.max(100_000_000)],
    ],
    estimated: [
      this.store.taxReturn()?.estimatedPayments ?? 0,
      [Validators.required, Validators.min(0), Validators.max(100_000_000)],
    ],
    shortCarry: [
      this.store.taxReturn()?.shortTermCapitalLossCarryover ?? 0,
      [Validators.required, Validators.min(0), Validators.max(100_000_000)],
    ],
    longCarry: [
      this.store.taxReturn()?.longTermCapitalLossCarryover ?? 0,
      [Validators.required, Validators.min(0), Validators.max(100_000_000)],
    ],
  });

  protected readonly cap = computed(() => {
    const rules = this.store.rules();
    if (!rules) return 0;
    return this.store.taxReturn()?.filingStatus === 'MarriedFilingJointly'
      ? rules.charitableCapMarriedFilingJointly
      : rules.charitableCapSingle;
  });
  protected over(): boolean {
    return this.cap() > 0 && this.form.controls.gifts.value > this.cap();
  }

  private codes(): string[] {
    return (this.store.taxReturn()?.w2s ?? []).flatMap((w) => w.box12Entries.map((e) => e.code));
  }
  protected readonly hasTips = computed(() => this.codes().includes('TP'));
  protected readonly hasOvertime = computed(() => this.codes().includes('TT'));

  protected async next(): Promise<void> {
    if (await this.store.saveExtras(
        this.form.controls.gifts.value,
        this.form.controls.estimated.value,
        this.form.controls.shortCarry.value,
        this.form.controls.longCarry.value,
      ))
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'review']);
  }
}
