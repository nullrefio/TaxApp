import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';

/** Public landing page: what the site is for, who it fits, and how to use it. */
@Component({
  selector: 'app-home-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="hero">
      <div class="wrap">
        <h1>File your W&#8209;2 taxes.</h1>
        <p class="lead">Easy questions. You print and mail it.</p>
        @if (auth.isSignedIn()) {
          <a routerLink="/returns" class="btn primary big">Go to my returns</a>
        } @else {
          <a routerLink="/check" class="btn primary big">Start my 2025 return</a>
        }
        @if (!auth.isSignedIn()) {
          <p class="price">First, a few easy questions. No account yet.</p>
        }
        <p class="price"><strong>$8</strong> for one federal return &nbsp;·&nbsp; No extra fees</p>
      </div>
    </section>

    <section class="wrap">
      <div class="panel">
        <h2>How it works</h2>
        <ol class="steps">
          <li>
            <span class="n">1</span>
            <h3>Add your W&#8209;2</h3>
            <p>Upload it or type it in. More than one job? Add every W&#8209;2.</p>
          </li>
          <li>
            <span class="n">2</span>
            <h3>Answer a few questions</h3>
            <p>One question at a time.</p>
          </li>
          <li>
            <span class="n">3</span>
            <h3>Print, sign and mail</h3>
            <p>We show you where to send it.</p>
          </li>
        </ol>
        <a routerLink="/how-it-works" class="more">Read more about how it works</a>
      </div>
    </section>

    <section class="wrap block" aria-labelledby="fit">
      <h2 id="fit">Is this for me?</h2>
      <div class="grid two">
        <div class="card">
          <h3>Yes, if</h3>
          <ul>
            <li>You were paid by an employer (you have a W&#8209;2)</li>
            <li>You had one job or several</li>
            <li>You can print and mail a paper return</li>
          </ul>
        </div>
        <div class="card">
          <h3>Not yet, if</h3>
          <ul>
            <li>You worked for yourself or had other income</li>
            <li>You need a state return</li>
            <li>You want to file online</li>
          </ul>
        </div>
      </div>
      <p class="muted note">A mailed return takes longer to process, so a refund can take longer.</p>
    </section>

    <section class="wrap block final">
      <h2>Ready? Get your W&#8209;2.</h2>
      @if (auth.isSignedIn()) {
        <a routerLink="/returns" class="btn primary big">Go to my returns</a>
      } @else {
        <a routerLink="/check" class="btn primary big">Start my 2025 return</a>
      }
    </section>
  `,
  styles: `
    .wrap {
      max-width: var(--content-width);
      margin: 0 auto;
      padding: 0 16px;
    }
    .hero {
      text-align: center;
      padding: 64px 0 40px;
    }
    .hero h1 {
      font-size: clamp(2.6rem, 8vw, 4.2rem);
      line-height: 1.1;
      margin: 0 auto 16px;
      max-width: 12ch;
    }
    .lead {
      font-size: 1.35rem;
      color: var(--color-text-muted);
      margin: 0 0 28px;
    }
    .big {
      padding: 16px 32px;
      font-size: 1.2rem;
      min-height: 58px;
      border-radius: 999px;
    }
    .price {
      margin: 16px 0 0;
      color: var(--color-text-muted);
    }
    .panel {
      background: var(--color-surface-alt);
      border-radius: 20px;
      padding: 32px 24px;
      text-align: center;
    }
    .panel h2 {
      font-size: 1.8rem;
      margin-bottom: 24px;
    }
    .steps {
      list-style: none;
      margin: 0 0 16px;
      padding: 0;
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
      gap: 24px;
    }
    .steps h3 {
      font-size: 1.2rem;
      margin: 8px 0 4px;
    }
    .steps p {
      margin: 0;
      color: var(--color-text-muted);
    }
    .n {
      display: inline-grid;
      place-items: center;
      width: 48px;
      height: 48px;
      border-radius: 50%;
      font-size: 1.3rem;
      font-weight: 700;
      color: var(--color-primary-contrast);
      background: var(--color-primary);
    }
    .more {
      display: inline-block;
      margin-top: 8px;
      font-weight: 600;
    }
    .block {
      padding-top: 48px;
    }
    .block h2 {
      font-size: 1.8rem;
    }
    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(260px, 1fr));
      gap: 16px;
    }
    .grid h3 {
      font-size: 1.2rem;
    }
    .grid ul {
      margin: 0;
      padding-left: 22px;
    }
    .grid li {
      margin-bottom: 8px;
    }
    .note {
      margin: 16px 0 0;
    }
    .final {
      text-align: center;
      padding-bottom: 16px;
    }
  `,
})
export class HomePage {
  protected readonly auth = inject(AuthService);
}
