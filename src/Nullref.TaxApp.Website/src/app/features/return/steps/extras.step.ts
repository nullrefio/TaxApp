import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { YesNo } from '@shared/components/yes-no.component';
import { formatDollars } from '@shared/utilities/money';

@Component({
  selector: 'app-extras-step',
  imports: [ReactiveFormsModule, StepActions, YesNo],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="card">
      <h2>A few more questions</h2>
      <form [formGroup]="form">
        @if (cap() > 0) {
          <app-yes-no
            id="giftq"
            question="Did you give cash to a charity?"
            help="A church or a group that helps people."
            [value]="gift()"
            (answer)="gift.set($event)"
          />
          @if (gift()) {
            <div class="field">
              <label for="gifts">How much did you give in {{ store.taxReturn()?.taxYear }}?</label>
              <input id="gifts" type="number" inputmode="numeric" min="0" step="1" formControlName="gifts" />
              @if (over()) {
                <span class="hint">We can count up to {{ money(cap()) }}.</span>
              }
            </div>
          }
        }

        <app-yes-no
          id="estq"
          question="Did you send the IRS money during the year?"
          help="Most people did not. Money taken from your paycheck does not count here."
          [value]="paid()"
          (answer)="paid.set($event)"
        />
        @if (paid()) {
          <div class="field">
            <label for="estimated">How much did you send?</label>
            <input id="estimated" type="number" inputmode="numeric" min="0" step="1" formControlName="estimated" />
            <span class="hint">Include last year's refund if you asked the IRS to keep it for this year.</span>
          </div>
        }

        <app-yes-no
          id="carryq"
          question="Did you lose money selling stocks last year and carry the loss over?"
          help="Most people did not."
          [value]="carry()"
          (answer)="carry.set($event)"
        />
        @if (carry()) {
          <div class="field">
            <label for="stCarry">Short-term loss from last year</label>
            <input id="stCarry" type="number" inputmode="numeric" min="0" step="1" formControlName="shortCarry" />
            <span class="hint">Put 0 if none. Use a plain number, no minus sign.</span>
          </div>
          <div class="field">
            <label for="ltCarry">Long-term loss from last year</label>
            <input id="ltCarry" type="number" inputmode="numeric" min="0" step="1" formControlName="longCarry" />
            <span class="hint">Put 0 if none.</span>
          </div>
        }
      </form>
      @if (hasTips()) {
        <div class="banner">Your W-2 shows tips (code TP). The tips deduction needs the job code in box 14 of that W-2.</div>
      }
      @if (hasOvertime()) {
        <div class="banner">Your W-2 shows overtime pay (code TT). We use it for the overtime deduction.</div>
      }
      <app-step-actions
        [back]="['../credits']"
        [disabled]="form.invalid || !answeredAll() || store.saving()"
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
  protected readonly gift = signal<boolean | null>(
    (this.store.taxReturn()?.charitableCashGifts ?? 0) > 0 ? true : null,
  );
  protected readonly paid = signal<boolean | null>(
    (this.store.taxReturn()?.estimatedPayments ?? 0) > 0 ? true : null,
  );
  protected readonly carry = signal<boolean | null>(
    (this.store.taxReturn()?.shortTermCapitalLossCarryover ?? 0) > 0 ||
    (this.store.taxReturn()?.longTermCapitalLossCarryover ?? 0) > 0
      ? true
      : null,
  );
  protected answeredAll(): boolean {
    return (this.cap() <= 0 || this.gift() !== null) && this.paid() !== null && this.carry() !== null;
  }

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
        this.gift() ? this.form.controls.gifts.value : 0,
        this.paid() ? this.form.controls.estimated.value : 0,
        this.carry() ? this.form.controls.shortCarry.value : 0,
        this.carry() ? this.form.controls.longCarry.value : 0,
      ))
      await this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'review']);
  }
}
