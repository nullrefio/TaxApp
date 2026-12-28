import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { ApiProblem, TaxReturnSummary } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { QuizClaim } from '@app/store/quiz-claim.service';
import { StatusChip } from '@shared/components/status-chip.component';

const currentTaxYear = 2025;

@Component({
  selector: 'app-returns-page',
  imports: [RouterLink, StatusChip],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page">
      <h1>Your returns</h1>
      @if (error()) {
        <div class="banner error" role="alert">{{ error() }}</div>
      }
      @for (item of returns(); track item.taxReturnId) {
        <div class="card row">
          <div>
            <strong>{{ item.taxYear }} federal return</strong>
            <app-status-chip [status]="item.status" />
          </div>
          <div>
            <a [routerLink]="['/return', item.taxReturnId]">Open</a>
            <button type="button" class="danger" (click)="remove(item)">Delete</button>
          </div>
        </div>
      } @empty {
        @if (loaded()) {
          <p class="muted">You have not started a return yet.</p>
        }
      }
      @if (loaded() && !hasCurrentYear()) {
        <section class="card start">
          <h2>Start your {{ year }} return</h2>
          <p class="muted">
            Upload your W-2 PDF and we fill in your return for you, or start with a blank return and
            enter everything yourself.
          </p>
          <div class="start-actions">
            <a routerLink="/import" class="btn primary">Start from my W-2</a>
            <button type="button" (click)="start()" [disabled]="busy()">Start without a W-2</button>
          </div>
        </section>
      }
    </main>
  `,
})
export class ReturnsPage implements OnInit {
  private readonly api = inject(TaxApiService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly claim = inject(QuizClaim);

  protected readonly year = currentTaxYear;
  protected readonly returns = signal<TaxReturnSummary[]>([]);
  protected readonly loaded = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  ngOnInit(): void {
    this.api
      .getTaxReturns()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) => {
          this.returns.set(list.items);
          this.loaded.set(true);
        },
        error: (problem: ApiProblem) => this.error.set(problem.messages[0]),
      });
  }

  protected hasCurrentYear(): boolean {
    return this.returns().some((r) => r.taxYear === currentTaxYear);
  }

  protected start(): void {
    this.busy.set(true);
    this.api
      .createTaxReturn(currentTaxYear)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: async (created) => {
          const answered = await this.claim.applyTo(created.taxReturnId);
          await this.router.navigate(['/return', created.taxReturnId, answered ? 'household' : 'fit']);
        },
        error: (problem: ApiProblem) => {
          this.busy.set(false);
          this.error.set(problem.messages[0]);
        },
      });
  }

  protected remove(item: TaxReturnSummary): void {
    if (!confirm(`Delete your ${item.taxYear} return and everything in it? This cannot be undone.`))
      return;
    this.api
      .deleteTaxReturn(item.taxReturnId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () =>
          this.returns.update((list) => list.filter((r) => r.taxReturnId !== item.taxReturnId)),
        error: (problem: ApiProblem) => this.error.set(problem.messages[0]),
      });
  }
}
