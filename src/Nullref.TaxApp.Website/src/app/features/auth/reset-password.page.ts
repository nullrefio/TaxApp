import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiProblem } from '@core/api/api.types';
import { TaxApiService } from '@core/api/tax-api.service';
import { authStyles } from './auth-form.styles';

/** Two modes on one page: with ?token= it sets a new password, otherwise it asks for the reset email. */
@Component({
  selector: 'app-reset-password-page',
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: authStyles,
  template: `
    <main class="page auth">
      <div class="card">
        <h1>Reset your password</h1>
        @if (done()) {
          <p>
            {{
              token()
                ? 'Your password was changed.'
                : 'If that email has an account, a reset link is on its way.'
            }}
          </p>
          <a routerLink="/sign-in">Back to sign in</a>
        } @else {
          @if (error()) {
            <div class="banner error" role="alert">{{ error() }}</div>
          }
          @if (token()) {
            <form [formGroup]="resetForm" (ngSubmit)="reset()">
              <div class="field">
                <label for="newPassword">New password</label>
                <input
                  id="newPassword"
                  type="password"
                  autocomplete="new-password"
                  formControlName="newPassword"
                />
              </div>
              <button class="primary" type="submit" [disabled]="resetForm.invalid || busy()">
                Change password
              </button>
            </form>
          } @else {
            <form [formGroup]="requestForm" (ngSubmit)="request()">
              <div class="field">
                <label for="email">Email</label>
                <input id="email" type="email" autocomplete="username" formControlName="email" />
              </div>
              <button class="primary" type="submit" [disabled]="requestForm.invalid || busy()">
                Send reset link
              </button>
            </form>
          }
        }
      </div>
    </main>
  `,
})
export class ResetPasswordPage {
  /** Bound from the ?token= query parameter by withComponentInputBinding. */
  readonly token = input<string>();

  private readonly api = inject(TaxApiService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly busy = signal(false);
  protected readonly done = signal(false);
  protected readonly error = signal('');
  protected readonly requestForm = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
  });
  protected readonly resetForm = this.fb.group({ newPassword: ['', Validators.required] });

  protected request(): void {
    this.send(this.api.requestPasswordReset(this.requestForm.getRawValue().email));
  }

  protected reset(): void {
    this.send(this.api.resetPassword(this.token()!, this.resetForm.getRawValue().newPassword));
  }

  private send(call: ReturnType<TaxApiService['requestPasswordReset']>): void {
    this.busy.set(true);
    this.error.set('');
    call.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.done.set(true),
      error: (problem: ApiProblem) => {
        this.busy.set(false);
        this.error.set(problem.messages[0] ?? 'Something went wrong. Try again.');
      },
    });
  }
}
