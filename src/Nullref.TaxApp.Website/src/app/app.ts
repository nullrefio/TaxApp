import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="bar">
      <div class="bar-inner">
        <a routerLink="/" class="brand"><img class="logo" src="logo.svg" alt="" width="32" height="32" /> Tax Wizard</a>
        <nav class="nav" aria-label="Main">
          <a routerLink="/" routerLinkActive="active" [routerLinkActiveOptions]="{ exact: true }">Home</a>
          @if (auth.isSignedIn()) {
            <a routerLink="/returns" routerLinkActive="active">My returns</a>
          }
        </nav>
        <div class="who">
          @if (auth.isSignedIn()) {
            <span class="muted email">{{ auth.account()?.email }}</span>
            <button type="button" (click)="auth.signOut()">Sign out</button>
          } @else {
            <a routerLink="/sign-in" class="btn">Sign in</a>
            <a routerLink="/sign-up" class="btn primary">Get started</a>
          }
        </div>
      </div>
    </header>
    <router-outlet />
    <footer class="foot">
      <div class="foot-inner muted">
        Tax Wizard prepares a U.S. federal return for W-2 income only (tax year 2026) and does not
        e-file. It is not tax, legal or financial advice. Check every number before you sign and mail.
      </div>
    </footer>
  `,
  styles: `
    :host {
      display: flex;
      min-height: 100vh;
      flex-direction: column;
    }
    :host > router-outlet + * {
      flex: 1 0 auto;
    }
    .bar {
      position: sticky;
      top: 0;
      z-index: 10;
      background: color-mix(in srgb, var(--color-surface) 85%, transparent);
      backdrop-filter: blur(10px);
      border-bottom: 1px solid var(--color-border);
    }
    .bar-inner {
      max-width: var(--content-width);
      margin: 0 auto;
      display: flex;
      gap: 20px;
      align-items: center;
      padding: 12px 16px;
    }
    .brand {
      display: flex;
      align-items: center;
      gap: 10px;
      font-weight: 700;
      font-size: 1.05rem;
      letter-spacing: -0.01em;
      text-decoration: none;
      color: var(--color-text);
    }
    .logo {
      width: 32px;
      height: 32px;
      border-radius: 9px;
    }
    .nav {
      display: flex;
      gap: 4px;
      margin-right: auto;
    }
    .nav a {
      padding: 6px 12px;
      border-radius: 8px;
      text-decoration: none;
      color: var(--color-text-muted);
    }
    .nav a:hover,
    .nav a.active {
      color: var(--color-text);
      background: var(--color-surface-alt);
    }
    .who {
      display: flex;
      gap: 10px;
      align-items: center;
    }
    .email {
      font-size: 0.9rem;
    }
    .foot {
      margin-top: 48px;
      border-top: 1px solid var(--color-border);
    }
    .foot-inner {
      max-width: var(--content-width);
      margin: 0 auto;
      padding: 20px 16px;
      font-size: 0.85rem;
    }
    @media (max-width: 640px) {
      .email {
        display: none;
      }
      .bar-inner {
        gap: 8px;
      }
    }
  `,
})
export class App {
  protected readonly auth = inject(AuthService);
}
