import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ApiProblem } from '@core/api/api.types';
import { AuthService } from '@core/auth/auth.service';
import { applyProblem } from '@shared/components/field-errors';
import { authStyles } from './auth-form.styles';

@Component({
  selector: 'app-sign-up-page',
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: authStyles,
  template: `
    <main class="page auth">
      <form class="card" [formGroup]="form" (ngSubmit)="submit()">
        <h1>Create an account</h1>
        <p class="muted">
          Your return is saved to this account so you can stop and come back on any device.
        </p>
        @for (message of errors(); track message) {
          <div class="banner error" role="alert">{{ message }}</div>
        }
        <div class="field">
          <label for="email">Email</label>
          <input id="email" type="email" autocomplete="username" formControlName="email" />
          @if (form.controls.email.getError('server')) {
            <span class="error">{{ form.controls.email.getError('server') }}</span>
          }
        </div>
        <div class="field">
          <label for="password">Password</label>
          <input
            id="password"
            type="password"
            autocomplete="new-password"
            formControlName="password"
          />
          <span class="hint">Use a long password. A phrase of several words works well.</span>
          @if (form.controls.password.getError('server')) {
            <span class="error">{{ form.controls.password.getError('server') }}</span>
          }
        </div>
        <button class="primary" type="submit" [disabled]="form.invalid || busy()">
          Create account
        </button>
        <div class="links"><a routerLink="/sign-in">I already have an account</a></div>
      </form>
    </main>
  `,
})
export class SignUpPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly busy = signal(false);
  protected readonly errors = signal<string[]>([]);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });

  protected submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.errors.set([]);
    this.auth
      .signUp(this.form.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => void this.router.navigate(['/returns']),
        error: (problem: ApiProblem) => {
          this.busy.set(false);
          this.errors.set(applyProblem(problem, this.form.controls));
        },
      });
  }
}
