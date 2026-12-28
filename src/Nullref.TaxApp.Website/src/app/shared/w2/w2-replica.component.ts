import { ChangeDetectionStrategy, Component, model } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { W2Values } from './w2-values';

type TextKey =
  | 'taxYear'
  | 'firstName'
  | 'middleInitial'
  | 'lastName'
  | 'addressLine1'
  | 'city'
  | 'state'
  | 'postalCode'
  | 'employerName'
  | 'ein'
  | 'employerAddress'
  | 'employerCityStateZip';

type MoneyKey = 'box1' | 'box2' | 'box3' | 'box4' | 'box5' | 'box6' | 'box7' | 'box8' | 'box10';

type FlagKey = 'isStatutoryEmployee' | 'hasRetirementPlan' | 'hasThirdPartySickPay';

/**
 * A W-2 laid out like the paper form, with every box editable so the person can fix anything we read wrong. The Social
 * Security number box is always stars: it is not read, not shown, not sent and not saved. The person types it on the
 * print step.
 */
@Component({
  selector: 'app-w2-replica',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .w2 {
      border: 2px solid var(--color-text);
      border-radius: 6px;
      background: var(--color-surface);
      display: grid;
      grid-template-columns: repeat(6, 1fr);
      font-size: 0.95rem;
    }
    .cell {
      border: 1px solid var(--color-border);
      padding: 6px 8px 8px;
      display: flex;
      flex-direction: column;
      gap: 4px;
      min-width: 0;
    }
    .cell label,
    .cell .label {
      font-size: 0.8rem;
      color: var(--color-text-muted);
      line-height: 1.25;
    }
    .cell input[type='text'],
    .cell input:not([type]) {
      width: 100%;
      min-height: 44px;
      font-size: 1rem;
      box-sizing: border-box;
    }
    .k {
      font-weight: 700;
      margin-right: 4px;
      color: var(--color-text);
    }
    .span6 {
      grid-column: span 6;
    }
    .span3 {
      grid-column: span 3;
    }
    .span2 {
      grid-column: span 2;
    }
    .stars {
      font-size: 1.3rem;
      letter-spacing: 0.12em;
      font-variant-numeric: tabular-nums;
      min-height: 44px;
      display: flex;
      align-items: center;
      color: var(--color-text-muted);
    }
    .note {
      font-size: 0.85rem;
      color: var(--color-text-muted);
    }
    .row {
      display: grid;
      grid-template-columns: 96px 1fr;
      gap: 6px;
    }
    .flags {
      display: grid;
      gap: 6px;
    }
    .flags label {
      display: flex;
      gap: 8px;
      align-items: center;
      font-size: 0.95rem;
      color: var(--color-text);
    }
    .money {
      text-align: right;
      font-variant-numeric: tabular-nums;
    }
    @media (max-width: 640px) {
      .w2 {
        grid-template-columns: 1fr 1fr;
      }
      .span6,
      .span3 {
        grid-column: span 2;
      }
      .span2 {
        grid-column: span 1;
      }
    }
  `,
  template: `
    <div class="w2" role="group" aria-label="Your W-2, one box at a time">
      <div class="cell span3">
        <span class="label"><span class="k">a</span>Employee's social security number</span>
        <div
          class="stars"
          aria-label="Hidden. We never read, show or keep your Social Security number."
        >
          ***-**-****
        </div>
        <span class="note"
          >We never keep your Social Security number. You type it yourself when you print.</span
        >
      </div>
      <div class="cell span3">
        <label for="w2-ein"><span class="k">b</span>Employer identification number (EIN)</label>
        <input
          id="w2-ein"
          inputmode="numeric"
          autocomplete="off"
          [ngModel]="v().ein"
          (ngModelChange)="text('ein', $event)"
        />
      </div>

      <div class="cell span6">
        <label for="w2-employer"><span class="k">c</span>Employer's name</label>
        <input
          id="w2-employer"
          autocomplete="off"
          [ngModel]="v().employerName"
          (ngModelChange)="text('employerName', $event)"
        />
        <label for="w2-employer-address">Employer's street address</label>
        <input
          id="w2-employer-address"
          autocomplete="off"
          [ngModel]="v().employerAddress"
          (ngModelChange)="text('employerAddress', $event)"
        />
        <label for="w2-employer-csz">City, state and ZIP code</label>
        <input
          id="w2-employer-csz"
          autocomplete="off"
          [ngModel]="v().employerCityStateZip"
          (ngModelChange)="text('employerCityStateZip', $event)"
        />
      </div>

      <div class="cell span3">
        <label for="w2-first"><span class="k">e</span>Your first name</label>
        <div class="row">
          <input
            id="w2-mi"
            aria-label="Middle initial"
            maxlength="1"
            placeholder="MI"
            [ngModel]="v().middleInitial"
            (ngModelChange)="text('middleInitial', $event)"
          />
          <input
            id="w2-first"
            autocomplete="off"
            [ngModel]="v().firstName"
            (ngModelChange)="text('firstName', $event)"
          />
        </div>
      </div>
      <div class="cell span3">
        <label for="w2-last">Your last name</label>
        <input
          id="w2-last"
          autocomplete="off"
          [ngModel]="v().lastName"
          (ngModelChange)="text('lastName', $event)"
        />
      </div>

      <div class="cell span6">
        <label for="w2-address"><span class="k">f</span>Your street address</label>
        <input
          id="w2-address"
          autocomplete="off"
          [ngModel]="v().addressLine1"
          (ngModelChange)="text('addressLine1', $event)"
        />
      </div>
      <div class="cell span3">
        <label for="w2-city">City</label>
        <input
          id="w2-city"
          autocomplete="off"
          [ngModel]="v().city"
          (ngModelChange)="text('city', $event)"
        />
      </div>
      <div class="cell span2">
        <label for="w2-state">State</label>
        <input
          id="w2-state"
          maxlength="2"
          autocomplete="off"
          [ngModel]="v().state"
          (ngModelChange)="text('state', $event)"
        />
      </div>
      <div class="cell">
        <label for="w2-zip">ZIP</label>
        <input
          id="w2-zip"
          inputmode="numeric"
          autocomplete="off"
          [ngModel]="v().postalCode"
          (ngModelChange)="text('postalCode', $event)"
        />
      </div>

      <div class="cell span3">
        <label for="w2-box1"><span class="k">1</span>Wages, tips, other compensation</label>
        <input
          id="w2-box1"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box1"
          (ngModelChange)="money('box1', $event)"
        />
      </div>
      <div class="cell span3">
        <label for="w2-box2"><span class="k">2</span>Federal income tax withheld</label>
        <input
          id="w2-box2"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box2"
          (ngModelChange)="money('box2', $event)"
        />
      </div>
      <div class="cell span3">
        <label for="w2-box3"><span class="k">3</span>Social security wages</label>
        <input
          id="w2-box3"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box3"
          (ngModelChange)="money('box3', $event)"
        />
      </div>
      <div class="cell span3">
        <label for="w2-box4"><span class="k">4</span>Social security tax withheld</label>
        <input
          id="w2-box4"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box4"
          (ngModelChange)="money('box4', $event)"
        />
      </div>
      <div class="cell span3">
        <label for="w2-box5"><span class="k">5</span>Medicare wages and tips</label>
        <input
          id="w2-box5"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box5"
          (ngModelChange)="money('box5', $event)"
        />
      </div>
      <div class="cell span3">
        <label for="w2-box6"><span class="k">6</span>Medicare tax withheld</label>
        <input
          id="w2-box6"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box6"
          (ngModelChange)="money('box6', $event)"
        />
      </div>
      <div class="cell span2">
        <label for="w2-box7"><span class="k">7</span>Social security tips</label>
        <input
          id="w2-box7"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box7"
          (ngModelChange)="money('box7', $event)"
        />
      </div>
      <div class="cell span2">
        <label for="w2-box8"><span class="k">8</span>Allocated tips</label>
        <input
          id="w2-box8"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box8"
          (ngModelChange)="money('box8', $event)"
        />
      </div>
      <div class="cell span2">
        <label for="w2-box10"><span class="k">10</span>Dependent care benefits</label>
        <input
          id="w2-box10"
          class="money"
          inputmode="decimal"
          autocomplete="off"
          placeholder="0.00"
          [ngModel]="v().box10"
          (ngModelChange)="money('box10', $event)"
        />
      </div>

      <div class="cell span6">
        <span class="label"
          ><span class="k">12</span>Codes (a letter) and amounts. Leave empty if there are
          none.</span
        >
        @for (line of v().box12; track $index; let i = $index) {
          <div class="row">
            <input
              [attr.aria-label]="'Box 12 code, line ' + (i + 1)"
              maxlength="2"
              placeholder="Code"
              [ngModel]="line.code"
              (ngModelChange)="box12(i, 'code', $event)"
            />
            <input
              class="money"
              [attr.aria-label]="'Box 12 amount, line ' + (i + 1)"
              inputmode="decimal"
              placeholder="0.00"
              [ngModel]="line.amount"
              (ngModelChange)="box12(i, 'amount', $event)"
            />
          </div>
        }
      </div>

      <div class="cell span6">
        <span class="label"
          ><span class="k">13</span>Check the ones that are checked on your paper W-2</span
        >
        <div class="flags">
          <label
            ><input
              type="checkbox"
              [ngModel]="v().isStatutoryEmployee"
              (ngModelChange)="flag('isStatutoryEmployee', $event)"
            />
            Statutory employee</label
          >
          <label
            ><input
              type="checkbox"
              [ngModel]="v().hasRetirementPlan"
              (ngModelChange)="flag('hasRetirementPlan', $event)"
            />
            Retirement plan</label
          >
          <label
            ><input
              type="checkbox"
              [ngModel]="v().hasThirdPartySickPay"
              (ngModelChange)="flag('hasThirdPartySickPay', $event)"
            />
            Third-party sick pay</label
          >
        </div>
      </div>

      <div class="cell span6">
        <label for="w2-year">Tax year of this W-2</label>
        <input
          id="w2-year"
          inputmode="numeric"
          maxlength="4"
          autocomplete="off"
          [ngModel]="v().taxYear"
          (ngModelChange)="text('taxYear', $event)"
        />
        <span class="note">Boxes 9, 11, 14 and 15 to 20 are not needed.</span>
      </div>
    </div>
  `,
})
export class W2ReplicaComponent {
  /** The boxes. Two-way: `[(values)]`. */
  readonly values = model.required<W2Values>();

  protected v(): W2Values {
    return this.values();
  }

  protected text(key: TextKey, value: string): void {
    this.values.update((current) => ({ ...current, [key]: value }));
  }

  protected money(key: MoneyKey, value: string): void {
    this.values.update((current) => ({ ...current, [key]: value }));
  }

  protected flag(key: FlagKey, value: boolean): void {
    this.values.update((current) => ({ ...current, [key]: value }));
  }

  protected box12(index: number, field: 'code' | 'amount', value: string): void {
    this.values.update((current) => ({
      ...current,
      box12: current.box12.map((line, i) => (i === index ? { ...line, [field]: value } : line)),
    }));
  }
}
