import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Router } from '@angular/router';
import { CalculationLine, TaxForm } from '@core/api/api.types';
import { ReturnDraftStore } from '@app/store/return-draft.store';
import { StepActions } from '@shared/components/step-actions.component';
import { formatDollars } from '@shared/utilities/money';

const formTitles: Record<TaxForm, string> = {
  Form1040: 'Form 1040',
  Schedule1A: 'Schedule 1-A (tips, overtime, senior deductions)',
  Schedule8812: 'Schedule 8812 (child tax credit)',
};

@Component({
  selector: 'app-review-step',
  imports: [StepActions],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (calculation(); as calc) {
      <section class="card">
        <h2>{{ calc.refundAmount > 0 ? 'Your refund' : 'Amount you owe' }}</h2>
        <p class="big">{{ money(calc.refundAmount > 0 ? calc.refundAmount : calc.amountOwed) }}</p>
        <p class="muted">
          Calculated with the {{ calc.rulesVersion }} rules. Click a line to see how it was
          computed.
        </p>
        @if (!isFinal()) {
          <div class="banner">
            The {{ store.taxReturn()?.taxYear }} tax rules in this app are still a draft. Do not
            file until they are marked final.
          </div>
        }
      </section>

      @for (group of groups(); track group.form) {
        <section class="card">
          <h3>{{ group.title }}</h3>
          <table class="lines">
            <thead>
              <tr>
                <th>Line</th>
                <th class="amount">Amount</th>
              </tr>
            </thead>
            <tbody>
              @for (line of group.lines; track line.lineId) {
                <tr>
                  <td>
                    <details>
                      <summary>{{ line.label }}</summary>
                      <p class="muted">{{ line.explanation }}</p>
                    </details>
                  </td>
                  <td class="amount">{{ money(line.amount) }}</td>
                </tr>
              }
            </tbody>
          </table>
        </section>
      }
    } @else if (loading()) {
      <p>Calculating…</p>
    }
    <app-step-actions
      [back]="['../extras']"
      label="Continue to print"
      [disabled]="!calculation() || store.saving()"
      (next)="next()"
    />
  `,
  styles: `
    .big {
      font-size: 2.2rem;
      font-weight: 700;
      margin: 0;
    }
  `,
})
export class ReviewStep implements OnInit {
  protected readonly store = inject(ReturnDraftStore);
  private readonly router = inject(Router);
  protected readonly money = formatDollars;
  protected readonly loading = signal(true);
  protected readonly isFinal = computed(() => this.store.rules()?.isFinal ?? false);

  protected readonly calculation = computed(() => {
    const calculation = this.store.calculation();
    return calculation && !calculation.isStale ? calculation : null;
  });

  protected readonly groups = computed(() => {
    const lines = this.calculation()?.lines ?? [];
    return (Object.keys(formTitles) as TaxForm[])
      .map((form) => ({
        form,
        title: formTitles[form],
        lines: lines.filter((l: CalculationLine) => l.form === form),
      }))
      .filter((g) => g.lines.length > 0);
  });

  async ngOnInit(): Promise<void> {
    // Always recalculate on arrival: it is cheap, and it guarantees the numbers shown match the saved inputs.
    await this.store.calculate();
    this.loading.set(false);
  }

  protected next(): void {
    void this.router.navigate(['/return', this.store.taxReturn()!.taxReturnId, 'print']);
  }
}
