import { ChangeDetectionStrategy, Component, DestroyRef, inject, isDevMode, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { QuizSession } from '@core/quiz/quiz-session.service';
import { ApiProblem } from '@core/api/api.types';
import { AuthService } from '@core/auth/auth.service';
import { authStyles } from './auth-form.styles';

@Component({
  selector: 'app-sign-in-page',
  imports: [ReactiveFormsModule, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: authStyles,
  template: `
    <main class="page auth">
      <form class="card" [formGroup]="form" (ngSubmit)="submit()">
        <h1>Sign in</h1>
        @if (error()) {
          <div class="banner error" role="alert">{{ error() }}</div>
        }
        <div class="field">
          <label for="email">Email</label>
          <input id="email" type="email" autocomplete="username" formControlName="email" />
        </div>
        <div class="field">
          <label for="password">Password</label>
          <input
            id="password"
            type="password"
            autocomplete="current-password"
            formControlName="password"
          />
        </div>
        <button class="primary" type="submit" [disabled]="form.invalid || busy()">Sign in</button>
        <div class="links">
          <a routerLink="/sign-up">Create an account</a>
          <a routerLink="/reset-password">Forgot your password?</a>
        </div>
      </form>
    </main>
  `,
})
export class SignInPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly quiz = inject(QuizSession);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly busy = signal(false);
  protected readonly error = signal('');
  protected readonly form = inject(FormBuilder).nonNullable.group({
    // Dev builds prefill the seeded demo account (MockDataSeeder: demo2 has a saved return; demo1 is empty).
    // Production builds start blank.
    email: [isDevMode() ? 'demo2@example.com' : '', [Validators.required, Validators.email]],
    password: [isDevMode() ? 'DemoPassword-123' : '', Validators.required],
  });

  protected submit(): void {
    if (this.form.invalid) return;
    this.busy.set(true);
    this.error.set('');
    this.auth
      .signIn(this.form.getRawValue())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => void this.router.navigate([this.quiz.isComplete() ? '/start' : '/returns']),
        error: (problem: ApiProblem) => {
          this.busy.set(false);
          this.error.set(
            problem.status === 401 ? 'The email or password is not right.' : problem.messages[0],
          );
        },
      });
  }
}
