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

Routes: `/sign-up`, `/sign-in`, `/reset-password`, `/returns`, `/return/:taxReturnId/{fit,household,status,w2,hsa,extras,review,print}`.

## Conventions

- Path aliases `@app`, `@core`, `@shared`; no barrel files. Colours only through `var(--color-*)` tokens in `styles.css`; dark theme under `[data-theme='dark']`.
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
