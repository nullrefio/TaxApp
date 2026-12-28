import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';

/** Public page: what to get ready, the steps, how to mail it, and the common questions. Short and plain on purpose. */
@Component({
  selector: 'app-how-it-works-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main class="page">
      <h1>How it works</h1>

      <section class="card">
        <h2>Get these ready</h2>
        <ul>
          <li>Every W&#8209;2 you got for 2025</li>
          <li>Social Security numbers for you, your spouse and anyone you support</li>
          <li>Your mailing address</li>
          <li>Your bank routing and account numbers, if you want your refund by direct deposit</li>
        </ul>
      </section>

      <section class="card">
        <h2>The steps</h2>
        <ol>
          <li>Answer a few yes or no questions. You don't need an account yet. We tell you early if we can't do your return.</li>
          <li>Make a free account to save your answers.</li>
          <li>Tell us about you and anyone you support.</li>
          <li>Add each W&#8209;2. Upload it or type it in.</li>
          <li>See your refund or what you owe.</li>
          <li>Pay $8 and make your PDF.</li>
        </ol>
      </section>

      <section class="card">
        <h2>After you finish</h2>
        <ol>
          <li>Print every page.</li>
          <li>Sign and date it in ink.</li>
          <li>Clip your W&#8209;2 to the front.</li>
          <li>Put it in an envelope and mail it to the address on the last page.</li>
        </ol>
        <p class="muted">Use mail you can track, and keep a copy for yourself.</p>
      </section>

      <section class="card">
        <h2>Questions</h2>
        <details>
          <summary>Can I file online?</summary>
          <p>No. We make a return for you to print and mail. We do not file it for you.</p>
        </details>
        <details>
          <summary>I had more than one job.</summary>
          <p>That's fine. You get one W&#8209;2 from each employer. Add every one.</p>
        </details>
        <details>
          <summary>What does it cost?</summary>
          <p>$8 for one federal return. State returns are not included.</p>
        </details>
        <details>
          <summary>How long until I get my refund?</summary>
          <p>
            A mailed return takes the IRS longer than one filed online. After you mail it, you can check your refund
            with Where's My Refund on irs.gov.
          </p>
        </details>
        <details>
          <summary>Is my information safe?</summary>
          <p>Your Social Security number and bank details are stored encrypted.</p>
        </details>
      </section>

      <div class="cta">
        @if (auth.isSignedIn()) {
          <a routerLink="/returns" class="btn primary big">Go to my returns</a>
        } @else {
          <a routerLink="/check" class="btn primary big">Start my 2025 return</a>
        }
      </div>
    </main>
  `,
  styles: `
    h1 {
      font-size: 2.2rem;
    }
    .card h2 {
      font-size: 1.4rem;
    }
    ul,
    ol {
      margin: 0 0 8px;
      padding-left: 24px;
    }
    li {
      margin-bottom: 8px;
    }
    details {
      border-top: 1px solid var(--color-border);
      padding: 12px 0;
    }
    summary {
      cursor: pointer;
      font-weight: 600;
    }
    details p {
      margin: 8px 0 0;
      color: var(--color-text-muted);
    }
    .cta {
      text-align: center;
      margin-top: 24px;
    }
    .big {
      padding: 16px 32px;
      font-size: 1.2rem;
      min-height: 58px;
      border-radius: 999px;
    }
  `,
})
export class HowItWorksPage {
  protected readonly auth = inject(AuthService);
}
