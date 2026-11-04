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
        <p class="eyebrow">Federal tax year 2026 · W-2 income</p>
        <h1>Your W-2 tax return, done in minutes.</h1>
        <p class="lead">
          Upload your W-2, answer a few plain-English questions, and get a finished federal return
          you can print, sign and mail. No upsells, no tax jargon.
        </p>
        <div class="cta">
          @if (auth.isSignedIn()) {
            <a routerLink="/returns" class="btn primary big">Go to my returns</a>
          } @else {
            <a routerLink="/sign-up" class="btn primary big">Start your return</a>
            <a routerLink="/sign-in" class="btn big">I have an account</a>
          }
        </div>
        <ul class="proof" aria-label="Highlights">
          <li>No upsells</li>
          <li>Prints a mail-ready packet</li>
          <li>SSNs and bank details stored encrypted</li>
        </ul>
      </div>
    </section>

    <section class="wrap block" aria-labelledby="what">
      <h2 id="what">What this site is for</h2>
      <p class="muted section-lead">
        Tax Wizard does one job: it helps people whose income comes entirely from W-2 jobs prepare
        a federal return to file by mail.
      </p>
      <div class="grid">
        <article class="card tile">
          <h3>Guided, not guesswork</h3>
          <p>
            One question at a time, with a short explanation of why we ask. Entries are checked as
            you go and anything that looks off is flagged.
          </p>
        </article>
        <article class="card tile">
          <h3>The math, shown</h3>
          <p>
            Standard deduction, dependent credits, withholding and your refund or balance due are
            worked out for you, line by line.
          </p>
        </article>
        <article class="card tile">
          <h3>Ready to mail</h3>
          <p>
            Download a PDF packet with your forms filled in and a cover sheet showing where to send
            it. Print, sign, stamp, done.
          </p>
        </article>
      </div>
    </section>

    <section class="wrap block" aria-labelledby="how">
      <h2 id="how">How it works</h2>
      <ol class="steps">
        <li>
          <span class="n">1</span>
          <div>
            <h3>Create a free account</h3>
            <p>Your return is saved as you go, so you can stop and come back any time.</p>
          </div>
        </li>
        <li>
          <span class="n">2</span>
          <div>
            <h3>Check that this is a fit</h3>
            <p>A short checklist confirms your situation is covered. If it is not, you find out early.</p>
          </div>
        </li>
        <li>
          <span class="n">3</span>
          <div>
            <h3>Tell us about your household</h3>
            <p>Names, address, filing status and any dependents.</p>
          </div>
        </li>
        <li>
          <span class="n">4</span>
          <div>
            <h3>Add your W-2</h3>
            <p>
              Upload the W-2 PDF from your employer and we read the boxes for you to check, or type
              them in yourself. Joint filers add one per spouse.
            </p>
          </div>
        </li>
        <li>
          <span class="n">5</span>
          <div>
            <h3>Review and print</h3>
            <p>See your result and every line behind it, then download the packet, sign it and mail it.</p>
          </div>
        </li>
      </ol>
    </section>

    <section class="wrap block" aria-labelledby="need">
      <h2 id="need">Before you start</h2>
      <div class="grid two">
        <div class="card">
          <h3>Have these ready</h3>
          <ul>
            <li>Every W-2 you received for 2026</li>
            <li>Social Security numbers and birth dates for you, your spouse and any dependents</li>
            <li>Your mailing address</li>
            <li>Bank routing and account numbers, if you want your refund by direct deposit</li>
          </ul>
        </div>
        <div class="card">
          <h3>What is not covered</h3>
          <ul>
            <li>Income other than W-2 wages (freelance, investments, unemployment and so on)</li>
            <li>State and local returns</li>
            <li>Electronic filing: you print and mail your return</li>
            <li>Itemized deductions and other complex situations</li>
          </ul>
        </div>
      </div>
    </section>

    <section class="wrap block">
      <div class="card final-card">
        <h2>Ready when you are</h2>
        <p class="muted">It takes about as long as finding your W-2.</p>
        @if (auth.isSignedIn()) {
          <a routerLink="/returns" class="btn primary big">Go to my returns</a>
        } @else {
          <a routerLink="/sign-up" class="btn primary big">Create your free account</a>
        }
      </div>
    </section>
  `,
  styles: `
    .wrap {
      max-width: var(--content-width);
      margin: 0 auto;
      padding: 0 16px;
    }
    .hero {
      background: var(--gradient-hero);
      padding: 72px 0 56px;
      border-bottom: 1px solid var(--color-border);
    }
    .eyebrow {
      display: inline-block;
      margin: 0 0 16px;
      padding: 4px 12px;
      border-radius: 999px;
      background: var(--color-surface-alt);
      border: 1px solid var(--color-border);
      color: var(--color-primary);
      font-size: 0.85rem;
      font-weight: 600;
    }
    .hero h1 {
      font-size: clamp(2.2rem, 5.5vw, 3.4rem);
      max-width: 16ch;
      margin-bottom: 16px;
    }
    .lead {
      max-width: 56ch;
      font-size: 1.15rem;
      color: var(--color-text-muted);
      margin: 0 0 28px;
    }
    .cta {
      display: flex;
      gap: 12px;
      flex-wrap: wrap;
    }
    .big {
      padding: 8px 18px;
      font-size: 0.95rem;
    }
    .proof {
      list-style: none;
      display: flex;
      gap: 8px 24px;
      flex-wrap: wrap;
      padding: 0;
      margin: 28px 0 0;
      color: var(--color-text-muted);
      font-size: 0.92rem;
    }
    .proof li::before {
      content: '✓ ';
      color: var(--color-accent);
      font-weight: 700;
    }
    .block {
      padding-top: 56px;
    }
    .block h2 {
      font-size: 1.7rem;
    }
    .section-lead {
      max-width: 62ch;
      margin: -4px 0 24px;
    }
    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: 16px;
    }
    .grid.two {
      grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
    }
    .tile h3,
    .grid.two h3 {
      font-size: 1.1rem;
    }
    .tile p,
    .grid.two ul {
      margin: 0;
      color: var(--color-text-muted);
    }
    .grid.two ul {
      padding-left: 20px;
    }
    .grid.two li {
      margin-bottom: 6px;
    }
    .steps {
      list-style: none;
      margin: 0;
      padding: 0;
      display: grid;
      gap: 12px;
    }
    .steps li {
      display: flex;
      gap: 16px;
      align-items: flex-start;
      background: var(--color-surface);
      border: 1px solid var(--color-border);
      border-radius: var(--radius);
      padding: 16px 20px;
    }
    .steps h3 {
      font-size: 1.05rem;
      margin-bottom: 2px;
    }
    .steps p {
      margin: 0;
      color: var(--color-text-muted);
    }
    .n {
      flex: none;
      display: grid;
      place-items: center;
      width: 34px;
      height: 34px;
      border-radius: 50%;
      font-weight: 700;
      color: var(--color-primary-contrast);
      background: var(--color-primary);
    }
    .final-card {
      text-align: center;
      padding: 40px 20px;
      background: var(--gradient-hero), var(--color-surface);
    }
  `,
})
export class HomePage {
  protected readonly auth = inject(AuthService);
}
