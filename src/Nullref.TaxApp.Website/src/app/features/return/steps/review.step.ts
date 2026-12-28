import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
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
  imports: [StepActions, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (calculation(); as calc) {
      <section class="card">
        <h2>{{ calc.refundAmount > 0 ? 'You get back' : 'You owe' }}</h2>
        <p class="big">{{ money(calc.refundAmount > 0 ? calc.refundAmount : calc.amountOwed) }}</p>
        <p class="muted">This is our best number. Check it before you mail.</p>
        @if (!isFinal()) {
          <div class="banner">
            These {{ store.taxReturn()?.taxYear }} tax rules are not final yet. Wait before you mail.
          </div>
        }
      </section>

      @if (calc.printBlocker) {
        <section class="card" role="alert">
          <h2>We can't print this return yet</h2>
          <p>This is not your fault. {{ calc.printBlocker }}</p>
          <p>
            These free options may work for you:
            <a href="https://www.irs.gov/filing/free-file-do-your-federal-taxes-for-free" target="_blank" rel="noopener">IRS Free File</a>
            or <a href="https://www.irs.gov/vita" target="_blank" rel="noopener">VITA</a>.
          </p>
          <p><a routerLink="../w2">I made a mistake. Check my answers</a></p>
        </section>
      }

      <details class="card">
        <summary><strong>See how we got this number</strong></summary>
      @for (group of groups(); track group.form) {
        <section>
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
      </details>
    } @else if (loading()) {
      <p>One moment…</p>
    } @else {
      <section class="card">
        <h2>We couldn't work out your number yet</h2>
        <p>Read the message at the top. Then fix it in your W-2s or your answers.</p>
        <p><a routerLink="../w2">Check my W-2s</a></p>
        <p><a routerLink="../household">Check my household</a></p>
      </section>
    }
    <app-step-actions
      [back]="['../extras']"
      label="Looks right. Next"
      [disabled]="!calculation() || !!calculation()!.printBlocker || store.saving()"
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
