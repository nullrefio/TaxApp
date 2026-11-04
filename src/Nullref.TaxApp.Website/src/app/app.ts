import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="bar">
      <a routerLink="/returns" class="brand">Tax Wizard</a>
      @if (auth.isSignedIn()) {
        <span class="muted">{{ auth.account()?.email }}</span>
        <button type="button" (click)="auth.signOut()">Sign out</button>
      }
    </header>
    <router-outlet />
  `,
  styles: `
    .bar {
      display: flex;
      gap: 16px;
      align-items: center;
      padding: 12px 16px;
      background: var(--color-surface);
      border-bottom: 1px solid var(--color-border);
    }
    .brand {
      font-weight: 700;
      text-decoration: none;
      margin-right: auto;
    }
  `,
})
export class App {
  protected readonly auth = inject(AuthService);
}
