# Nullref.TaxApp.Website

Angular 22 front end for the W-2 tax wizard. Standalone components, `inject()`, signals, selector prefix `app-`, built to standards section 26. It is an npm project outside `TaxApp.slnx`; `npm run verify` is its gate.

## Layout

| Path | What it holds |
| --- | --- |
| `src/app/core/api` | `api.types.ts` (hand-written DTO mirror) and `TaxApiService`, the only class that touches `HttpClient` |
| `src/app/core/auth` | `AuthService` (token in `sessionStorage`), interceptor (adds bearer token, signs out on 401/403), `authGuard`, `stepGuard` |
| `src/app/store` | `ReturnDraftStore` (open return, calculation, rules in signals; the only caller of `TaxApiService` for return data) and `wizard-steps.ts` (pure step-order rules) |
| `src/app/features` | `auth` pages, `returns` list, `return` shell and the eight step components |
| `src/app/shared` | `StatusChip`, `StepActions`, `field-errors`, `money`, `states`, `test.utilities` (`autoSpy`) |

Routes: `/check/:screen` (public quiz), `/start`, `/how-it-works`, `/sign-up`, `/sign-in`, `/reset-password`, `/returns`, `/return/:taxReturnId/{fit,household,status,w2,hsa,extras,review,print}`.

## Conventions

- Path aliases `@app`, `@core`, `@shared`; no barrel files. Colours only through `var(--color-*)` tokens in `styles.css`; light theme only (no dark mode).
- Components read the store and never call the API. Each step saves on Next. SSNs and bank numbers are write-only: sent once, the page clears them, only last-4 digits come back.
- Subscriptions end with `takeUntilDestroyed`. Test doubles use `autoSpy`. Tests are Vitest, co-located `*.spec.ts`; Playwright e2e is in `e2e/`.
- Dev server port is pinned to 4217 (`package.json`, `angular.json`, `playwright.config.ts`) and that origin is in the API's `Cors:AllowedOrigins`. The API port is read in `proxy.conf.js` (default 5290, override `TAXAPP_API_URL`).

`features/import/` starts a return from a W-2 PDF: the page uploads it to `POST /api/v1/w2-import`, shows what was read, asks for the date of birth (a W-2 does not show it), then `W2ImportService` creates the return, filing status, filers and W-2s through the ordinary endpoints (deleting the half-built return if a step fails) and lands on the fit check. Up to two W-2s (joint). Box 12 codes are carried when the year's rules allow them (D, E, F, G, S, AA, BB, EE, C, DD, J, P, V, Y, TP, TT) and the rest are left out; W-2s the wizard would stop on (codes A, B, M, N, box 8, 10, 13) are refused up front. Dependents, eligibility answers, extras and bank details are still asked in the wizard.

## Known gaps and verification status

- **The API client is hand-written, not generated.** The plan calls for `ng-openapi-gen` from a committed `swagger.json`; neither exists yet because the API has not been built. To fix: run the API, `npm run generate`, commit `swagger.json` and `src/app/api`, then make `TaxApiService` delegate to the generated services (or delete it and update the store). `generate:check` fails on purpose until `swagger.json` exists, so `npm run verify` fails until then. Run the three steps separately meanwhile: `npm run lint`, `npm run test`, `npm run build`.
- Built and tested in the cloud only: `ng build` (development and production), 36 Vitest tests and ESLint passed against Angular 22 / TypeScript 6 / Vitest 4. Nothing has been run against the real API. The import flow was driven in headless Chromium against a stub API that used the real parser (upload, parse, create calls, landing on the fit step); the rest of the site was only screenshotted.
- `.npmrc` sets `legacy-peer-deps` because the Angular 22 peer ranges conflict with `angular-eslint`/`ng-openapi-gen` at install time.
- No `package-lock.json` is committed; the first `npm install` creates it.
- The `hsa` step (Form 8889 details per person: monthly coverage, own contributions, withdrawals) is required when a W-2 shows code W for someone with no HSA saved (`needsHsaDetails`), otherwise optional. It warns when the own contribution equals the code W amount.
- The review step does not show the EITC warning (no API field carries it yet) and the print step does not show the IRS mailing address (it is on the last page of the PDF; there is no endpoint for the address).
- The sign-up and reset flows depend on a real mail provider for password reset (see the API's `LoggingAccountMailer`).

## Phase 2 wizard

Steps are fit, household, status, w2, income, hsa, savings, credits, extras, review, print. Each step with logic has a pure `*-checks.ts` file and a spec (`hsa-checks`, `savings-checks`, `credits-checks`, `income-checks`). The income step has one card per document kind including Sale; Extras holds charitable gifts, estimated payments and capital loss carryovers. Types in `core/api/api.types.ts` mirror the API models by hand.

## Positioning

The home page sells simple W-2-only returns at a flat $8, printed and mailed by the client (no e-file, federal only). Keep claims to what the app does; the price is a plan until billing exists. See `../docs/market-research.md` and the root `AGENTS.md`.

## Design rules

Write for low-literacy phone users: short sentences, plain words, one question per screen, verb buttons, no jargon without a plain word first. See `../docs/ux-research.md`. Every step follows them now.

## Guided W-2 flow (2026-11-05)

`features/return/steps/w2.step.ts` shows the list of W-2s with a "Did you have another W-2?" question, and a one-question-per-screen flow to add or change one. `w2-flow.ts` holds the pure screen order (`w2Screens`, `hasOtherBoxes`, with a spec). `shared/components/w2-diagram.component.ts` is the "where to look" picture. The return shell shows the plain-language estimate and "Step X of 11". Unit tests (62) and the build pass; the flow was driven in headless Chromium against a stub API only. The fit check and household steps use the same one-question style (`fit-questions.ts`, `household-flow.ts`, both with specs). After the last W-2 the filer is asked "anything else to add?": No skips the income, HSA-free savings and credit steps and goes straight to review (or to HSA details when a W-2 needs them). The income, savings, credits and extras screens are still the older dense forms.

Stub-API browser checks are in `scripts/stub-checks/` (see its README). Unit tests: 71. The real API has not been used.

## Simple wizard and public pages (2026-11-05)

Light mode only; 18px base text, 52px inputs, 48px buttons, square checkboxes. `shared/components/yes-no.component.ts` (`app-yes-no`) is the big No/Yes question; savings, credits, extras and income each open with gate questions and only show the money fields after a Yes (a No saves 0). Next stays locked until every gate is answered. Print, review and status use shorter plain text; review hides the line-by-line detail in one "See how we got this number" block. Public pages: flat white header, centered home page, `/how-it-works` (alias `/instructions`). The print step is four short parts (address, Social Security numbers, bank only if they want a deposit, make the PDF and mail steps); `scripts/stub-checks/print-parts.js` drives it. The HSA step is short screens per person (has an HSA? which plan? own deposits? money taken out? split the family limit if both), driven by `scripts/stub-checks/hsa-flow.js`. Browser check: `scripts/stub-checks/public-and-gates.js` (stub API only). Unit tests 71, lint clean.

## Before-you-sign-up quiz (2026-11-05)

`/check` asks "can we do your taxes?" one question per page with no account: W-2? how many jobs? self-employed? rent? stocks/crypto/gambling? then the other fit stops (itemizing, married filing apart, not a resident all year, Marketplace insurance, alimony/moving/business health insurance, new vehicle loan, foreign account) and finally "OK to print and mail?". Each page has its own URL (`/check/<id>`; `stop` and `done` are pages too), so Back works; `check.guard.ts` blocks skipping ahead. The flow is pure code in `core/quiz/quiz-flow.ts` (the list of questions, stop text, `resolveScreen`, `eligibilityFromAnswers`); the answers are kept in `core/quiz/quiz-session.service.ts` (localStorage key `taxapp.quiz`, a random session id, 30 days, yes/no and a job count only, nothing personal). "Done" asks for the account. After sign-up or sign-in with a finished quiz the app goes to `/start` (upload W-2 or type it); creating the return then calls `QuizClaim.applyTo` (`store/quiz-claim.service.ts`), which saves the answers with the usual eligibility endpoint (so the API still decides) and clears them, and the wizard skips its own fit check. The fit step is still used for people who sign in without the quiz. Browser check: `scripts/stub-checks/check-flow.js`. Questions that read like fit-check questions live in `fit-questions.ts` and are reused. A W-2 can now be added before the account (below). Not done: a job-count hint on the W-2 step.

## W-2 before the account, replica page (2026-11-05)

After "Good news", `/check/w2` (`features/check/check-w2.page.ts`, route before `check/:screen`) lets the person upload a W-2 PDF, take or choose a photo, or type one. A PDF is read by `POST browser-session/w2/read`. A photo is read on the phone and never uploaded: `core/ocr/w2-photo-reader.service.ts` lazily imports Tesseract.js (`createWorker('eng', 1, ...)`), shrinks and greys the image on a canvas, and hands the word boxes to the pure parser `shared/w2/w2-ocr-parse.ts`, which matches each dollar box to the label printed above it and fills only the dollar boxes, EIN and tax year (never the SSN, names or addresses). The worker, the `tesseract-core*lstm.wasm.js` files and `eng.traineddata.gz` are copied from `node_modules` into `/ocr/` by the `assets` globs in `angular.json` (about 12 MB, fetched only when a photo is chosen; nothing comes from a third-party host). Either way the result fills `shared/w2/w2-replica.component.ts`, a copy of the paper W-2 with every box editable. The Social Security number box is always `***-**-****`: it is not read, shown, sent or saved, and the print step is where the person types it. Only the checked values are saved to the server session (`core/browser-session/browser-session.service.ts`, token in localStorage `taxapp.browser-session`, header `X-Browser-Session`); the quiz answers are synced best-effort when the person taps "Add my W-2 now". Pure logic and validation are in `shared/w2/w2-values.ts` (with a spec that fails if an SSN leaks into the saved shape). After sign-up `/start` calls `BrowserSession.claim()` and offers "Use the W-2 I already checked"; `ImportW2Page` fills its slots from the handoff (first W-2 to you, second to your spouse). Browser checks: `scripts/stub-checks/w2-replica.js` (PDF path) and `scripts/stub-checks/w2-photo.js` (draws a W-2, uploads it as a photo, checks the boxes, and that nothing was sent to the API). Unit tests 138, lint and build clean. Photo reading is only as good as the photo: the person always checks every box on the replica.
