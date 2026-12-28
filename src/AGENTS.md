# Nullref.TaxApp (src)

A wizard for simple W-2-only US federal returns that produces a printable Form 1040 packet. The product plan is `C:\code\TaxApp\W-2 Tax Wizard Plan.md`; the coding rules are `C:\code\standards\standards.md`. The platform is modelled on `C:\code\locumtenens\src`. This file records what exists, what deviates from the standard, and what has not been verified.

## Layout

| Project | State |
| --- | --- |
| `Nullref.TaxApp.Domain.Types` | Written: every `...Constants` enum, `PermissionConstants` with its category mapping, `DatabaseConstantValues.CollationName` |
| `Nullref.TaxApp.Infrastructure` | Written: `AutoTrimAttribute`, `ValidatableObjectExtensions`, `HtmlUtilityExtensions`, `ConfigurationProviders/ConfigurationExtensions` (`StandardConfig`), all copied from LocumTenens with the namespace changed; plus `Security/` with `PasswordHasher`, `PasswordPolicy`, `SecureToken`, `SecretProtector`, `JwtSettings`, `DataProtectionSettings` |
| `Nullref.TaxApp.DataStorage` | Written: eight entities, two jsonb payload classes, configurations, `DataContext`, `DataContextExtensions.UseTaxAppNpgsql` |
| `Nullref.TaxApp.DataStorage.Migrations` | Written: `DataMigrationContext`, design-time factory, runner `Program`, appsettings. Migrations `InitialCreate`, `Release1` and `BrowserSession` (the last applied to Postgres 16 in the cloud) |
| `Nullref.TaxApp.MockData` | Written: `MockDataSeeder` (demo1..N@example.com, shared password `DemoPassword-123`; demo1 is empty, the rest hold single / MFJ / head-of-household returns with W-2s; seeded SSNs start with 9; deterministic mulberry32; `smallTest: true` seeds 3 accounts). SSNs and bank numbers are encrypted with a checked-in throwaway key (`DemoKeyId`/`DemoKeyBase64`) — run the API with the same key to read seeded returns |
| `Nullref.TaxApp.MockData.TestHarness` | Written: console app that purges and reseeds the Postgres database in `ConnectionStrings:Default`. **Destructive** |
| `Nullref.TaxApp.Infrastructure.Tests` | Written: `SecretProtector` (round trip, nonce, tamper, wrong key, rotation), `PasswordHasher`, `SecureToken`, `PasswordPolicy` |
| `Nullref.TaxApp.DataStorage.Services.Core` | Written: `IServiceConfiguration`/`ServiceConfiguration` (adds `ISecretProtector`), `ServiceBase`, `DatabaseService` (`GetCallerAccount`), `UserContextModel`. Features written (uncompiled): Account (`AccountService`, `TokenService`, `IAccountMailer`), PasswordReset, TaxYear, TaxReturn, Eligibility, Filer, Dependent, W2, Calculation. **Form (PDF) slice not written**: it needs the IRS fillable PDFs and a PDF library, neither in the repo yet. Each service interface has its own `Features/<Name>` folder so the CommandQueryGenerator namespaces match under either reading of the standard. `IDateService`, `ICacheProvider`, `BaseUserContextService` are assumed to come from the Nullref packages (as in LocumTenens) — unverified |
| `Nullref.TaxApp.WebsiteApi` | Written: host only — `Program`, `Startup` (JSON+NodaTime, CORS from `Cors:AllowedOrigins`, JWT, `ISecretProtector` from `DataProtection`, fails fast without keys), `AppControllerBase`, `DefaultApiResponses`, response models, `ExceptionHandlerMiddleware`, `UserContextMiddleware`, `SecurityHeadersMiddleware`, MediatR/RateLimiter (`auth` policy)/Swagger installers. Controllers: `AccountController`, `TaxYearController`, `TaxReturnController` (all return-scoped routes). Authorization is `[Authorize(Roles = "Account")]`, not `[HasPermission]` (that attribute's package is not known here; `PermissionConstants` exist but are unused). Dev URL `http://localhost:5290`; copy `appsettings.Development.example.json` to `appsettings.Development.json` (gitignored). `DateService` and `MemoryCacheProvider` assumed to come from Nullref packages |
| `Nullref.TaxApp.TaxEngine` | Written: pure engine (references Domain.Types only). `Rules/TaxYear2025.json` (final; the app files tax year 2025) + `TaxYearRules`, `TaxYearRulesProvider` (loads embedded JSON, validates, fails fast), `TaxYearRulesValidator`; `TaxTable` (generated from the schedule); nine `ICalculationStep`s and `ReturnCalculator`; `ReturnWorksheet` with stable `LineIds`; `RuleNotSupportedException` (carries the gate reason) and `ReturnInputException`. Rules status is `draft`. Compiled and tested in a Linux scratch copy (.NET 10.0.403): 45 tests pass |
| `Nullref.TaxApp.TaxEngine.Tests` | Written: 20 golden returns (G1-G20) whose expected values come from an independent script, not the engine, plus rules, tax-table, ordering and gate tests. **Not yet checked by a second person** (the plan requires it) and far short of the plan's 40+ |
| `Nullref.TaxApp.Forms` | Written: `PacketBuilder` (fills IRS AcroForm PDFs with PDFsharp, appends the mailing sheet, all in memory), `PacketAssembler`, `FieldMap`/`FieldMap2025.json` (final, 10 forms), `HeaderKeys`, `WhereToFile2025.json` (final), `FormTemplates` (final 2025 IRS PDFs embedded from `Templates\2025\`). A missing template, map entry or PDF field throws instead of printing blank |
| `Nullref.TaxApp.Forms.Tests` | Written: 8 tests against a generated fixture AcroForm (passed in the cloud build) |
| `Nullref.TaxApp.Website` | Written: Angular 22 app, all seven wizard steps, auth, `ReturnDraftStore`. **Hand-written API client** (generation needs a built API); builds, lints and 19 unit tests pass in the cloud. See its `AGENTS.md` |
| `Nullref.TaxApp.DataStorage.Services.Core.Tests` | Written: pure-logic tests only (`ToEngineInput`, input hash, gate stops). Database-backed service tests are not started |
| `Nullref.TaxApp.WebsiteApi.ValidatorTests` | Written: plain-reflection convention tests (deviation from FluentReflection, see its `AGENTS.md`) |

Dependency order: Domain.Types <- Infrastructure <- DataStorage <- DataStorage.Services.Core <- WebsiteApi, with TaxEngine (Domain.Types only) <- Services.Core, Migrations <- DataStorage.

## Commands

From `src/`: `dotnet build` and `dotnet test`.

Add the first migration from `Nullref.TaxApp.DataStorage.Migrations`:
`dotnet ef migrations add InitialCreate -p . -s . --context DataMigrationContext`, then follow the standards section 6 workflow (copy the `[DbContext]` and `[Migration]` attributes onto the migration class, delete the `.Designer.cs`, read the generated SQL).

Local database: copy `Nullref.TaxApp.DataStorage.Migrations/appsettings.development.example.json` to `appsettings.development.json` (gitignored) and set the password. The database is `taxapp`.

## Conventions that already apply

- Enums are `int`-backed, `Unknown = 0` first, explicit values, append only (standards section 3).
- Secrets come from environment variables: `Jwt__SigningKey`, `DataProtection__Key`, `DataProtection__RetiredKeys__<id>`, `ConnectionStrings__Default`.
- `SecretProtector` output format is `keyId.nonce.tag.cipherText`; do not change it once any value is stored.
- Entities follow standards sections 3 and 4: `AuditableEntityBase`, nested `MaxLengthValues`, `[Indexed]` on foreign keys, `[EnumConstraint]` on enums, money as `decimal` with `[Precision(12, 2)]`, jsonb through `PropertyJsonNeverNull`, no `HasData`, no `ToTable`.
- `CreatedTimestamp` and `ModifiedTimestamp` come from `AuditableEntityBase`; the plan's `UpdatedTimestamp` on `TaxReturn` is the base's `ModifiedTimestamp`.

## Deviations from the standard and from the plan

- **Delete is explicit, not cascading.** The plan says deleting an account cascades through every child. `ContextBase` forces every relationship to `Restrict` (as it does in LocumTenens), so every configuration says `Restrict` and the Account service's `Delete` must remove tokens, calculations, W-2 box 12 entries, W-2s, dependents, filers, returns and then the account itself, in one `SaveChangesAsync`. Do not "fix" the configurations back to `Cascade`.
- **Unique composite stays fluent.** `TaxReturn (UserAccountId, TaxYear)` is a fluent `HasIndex(...).IsUnique()` because the attribute form builds a non-unique index in `Nullref.EFCore.Extensions` 2026.922.700 (LocumTenens deviation 2). Check the migration shows `unique: true`.
- **Single-tenant** (`ContextBase`), no `ReadSecondary()`, no background work in v1, `TaxEngine` outside `IModel` and DI, tax figures as embedded JSON (all as recorded in the plan).
- **Added enums the plan did not list:** `AccountTokenKindConstants` (needed by `AccountToken.Kind`) and `TaxFormConstants` (needed by the engine worksheet and `CalculationLine.Form`).
- **W-2 box 9** has no column: it is not on current W-2 forms. Boxes 3 and 5 are stored although the wizard in the plan does not ask for them yet.
- **`SecretProtector`** uses a dedicated `DataProtection:Key` with a key id, as the plan says, rather than LocumTenens' scheme of deriving the key from the JWT signing key.

## Known gaps and verification status

- 2026-12-28, on `Nullref.*` 2026.1227.1929 and `CommandQueryGenerator` 2026.1227.2027: restore into an empty package cache, build and the 324 .NET tests pass, the EF model has no pending changes, and the API starts and serves Swagger and a tax-year query. Nothing was run against Postgres. Two compiler warnings remain (`DataContext.Validate`, `PasswordResetService.Update`).
- Migrations exist (`InitialCreate`, `Release1`, `BrowserSession`); the first two were written before `dotnet ef` was available and have not been re-checked against Postgres. Historical note: The model uses `PropertyJsonNeverNull`, `[EnumConstraint]`, `[Precision]` and `[ModelIgnore]` from `Nullref.EFCore.Extensions`; their namespaces are assumed to be covered by the two `Nullref.EFCore.Extensions` global usings in `DataStorage/GlobalUsings.cs`, as in LocumTenens. A build will confirm.
- `[ModelIgnore]` is used on `EligibilityAnswers` and `CalculationLine` as the standards describe, but LocumTenens was not checked for an example of it.
- `Nullref.*` packages come from the public feed `https://nuget.nullref.io/index.json`; no local folder feed is needed. `Nullref.Common.FluentReflection` (named in the standards for convention tests) is not on that feed and is not referenced.
- `.editorconfig` is copied from LocumTenens.
- `PasswordHasher`, `SecureToken`, `SecretProtector` and `JwtSettings` do not yet carry `[SingletonLifetime]` or a settings interface from `Nullref.Common.DependencyInjection`; add them when the service layer references that package.
- Not yet in Infrastructure: the PII-masking Serilog policy.
- `PasswordPolicy` numbers (12 to 128 characters) are starting values; the plan sets none.
- `Box12CodeConstants` lists only the codes the plan names; the full allow-list is to be taken from `iw2w3.pdf`. `DependentRelationshipConstants` is a starting list, to be checked against Publication 501.
- The API and website ports are not chosen yet (standards section 26): pick them once, check them against the other platforms' `AGENTS.md`, and record them in the root `AGENTS.md`.
- `rebuild-db.bat` and `reset-db.bat` (repo root) are not written.
- Per-project `AGENTS.md` files and `SCHEMA.md` are not written yet.

### Engine decisions to confirm against the final IRS documents

- Tips and overtime: the amount is capped, then reduced by $100 per $1,000 of income over the threshold (`Schedule1AStep.ApplyCapAndPhaseOut`). The other reading (reduce the cap, then limit the amount) differs when the amount is below the cap.
- Additional Child Tax Credit: only the Child Tax Credit part can be refunded (the Credit for Other Dependents cannot); the three-or-more-children alternative uses box 4 + box 6 with no EITC reduction since EITC is out of scope.
- Qualifying child for the credit: relationship in the child set, under 17 at year end, SSN valid for work, lived with the filer at least 7 months. Anyone else claimed is an "other dependent".
- Tax Table rows: 0-5, 5-15, 15-25, then $25 rows to $3,000, then $50 rows to $100,000, tax on the row midpoint. Compare with the published table when the 2026 instructions post.
- Box 12: only TP and TT pass the engine; every other code throws `Box12CodeNotAllowed`. Common informational codes (for example DD) are therefore blocked until the allow-list is taken from iw2w3.pdf.
- Source citations in `TaxYear2026.json` name the document but not yet the section; the plan's figures were transcribed, not re-read from the PDFs.

### Service-layer decisions and gaps

- Printing: `GET /api/tax-returns/{id}/form` (`FormService`, the only place SSNs are decrypted) returns the PDF packet from the latest calculation and stores nothing. It is a 422 when there is no calculation, the calculation is stale, an SSN is missing, or the year's IRS PDFs/field map are not installed. Schedule 1-A is included only when its lines are non-zero, Schedule 8812 likewise. Only the first four dependents are printed. Direct deposit routing/account numbers are not printed yet. `WhereToFile` is registered for 2026 only.
- To finish printing for a year: drop the IRS PDFs into `Forms\Templates\<year>\`, list every field name in `FieldMap<year>.json` (each form needs its engine line ids and the `HeaderKeys`), populate `WhereToFile<year>.json`, and set both statuses to "final".
- Ownership: every return-scoped service loads the return through `OwnedBy(_userContextService.UserId)`, so another account's return is a 404.
- Password reset needs a mail provider. `LoggingAccountMailer` only logs that a send was requested (no token, no address), so a reset cannot complete until a real `IAccountMailer` exists.
- The wizard order is: return (filing status) -> filers -> W-2s. `FilerService` requires a filing status first; moving away from joint deletes the spouse and the spouse's W-2.
- Calculating sets the return to `Ready`; any later input edit sets it back to `Draft`, and `IsStale` on the calculation compares an input hash.
- W-2 gate checks run at entry (`W2Service.ThrowIfStopped`) and again in the engine.
- Email verification is not enforced (open question in the plan); `IsEmailVerified` stays false.
- Unverified assumptions: `ThrowIfNotFoundAsync`, `EmptyIsNull`, `ToListModel(new SearchCriteriaModel())`, `ModelErrorCollection.ThrowError`, `[LocalDateRange]`, `AbstractValidatableModel` and the generated command/query namespaces are used as the standards and LocumTenens describe them.

## Phase 2 additions (waves A-F)

Status and open items live in the project doc `phase2-implementation-status.md`; the plan is `phase2-common-returns-plan.md`.

- **Engine steps** (order matters): Hsa, Income, StandardDeduction, Schedule1A, Charitable, TaxableIncome, CapitalLossCarryover, Tax, DependentCareCredit, EducationCredit, SaversCredit, Schedule8812, AdditionalMedicareTax, TotalTax, ExcessSocialSecurity, EarnedIncomeCredit, Payments. Credits reduce tax in the order care, education, Saver's, CTC.
- **Income documents** (`IncomeDocument`, kinds Interest, Dividends, SocialSecurity, Retirement, Unemployment, Sale) are created through the income step; `IncomeDocumentService.ThrowIfInvalid` stops unsupported cases (REIT or foreign-tax dividends, SSA lump sum, 1099-B without reported basis or with adjustments).
- **Gate reasons 24-30** cover EITC tie-breaker, IRA cases, dependent-care deemed income and age 13, student under 24 AOTC, and capital gains needing Form 8949. Unsupported items throw `RuleNotSupportedException`; never silently ignore them.
- **Rules data**: all 2026 figures are in `TaxYear2026.json`; draft figures awaiting a second-person check are listed in the status doc.
- **Wizard steps**: fit, household, status, w2, income, hsa, savings, credits, extras, review, print.
- **Not built**: PDF templates and field map for Forms 8959, 8889, 8880, 2441, 8863 and Schedules 1, 2, 3, B, D, EIC; Form 8949; Form 2441 Part III.

## Market and positioning (2026-11-05)

Full notes in `docs/market-research.md`. Summary: we target the easiest returns (W-2 wages, standard deduction), goal 100,000 returns at $8 = $800,000. The client prints, signs and mails; federal only, no e-file, no state. Market size of 50-70M easy returns is the owner's figure, backed loosely by an NBER estimate that the IRS could pre-fill 62-73M returns (not the same as W-2-only). Paper filing is only about 4% of returns (5.8M in 2025) and falling, so the paper-only niche is small. Free federal filing exists (IRS Free File, Cash App Taxes, FreeTaxUSA, free tiers), so the pitch is flat price, no upsells, speed and trust, not "cheapest". People choose a method for ease (26%), cost (20%), accuracy (18%). Direct File ended after 2025. The website home page carries this positioning; the $8 price there is a stated plan, and billing is not built.

## Audience and design rules (2026-11-05)

Target user: lowest-educated filers, factory and retail workers, people with several W-2s from changing jobs, mostly on phones. Everything must be simple: little text, 6th-grade words, one question per screen, big buttons, progress shown, save as you go, a live refund estimate. Copy the simplicity of FreeTaxUSA (one headline, one button, one price), not TurboTax or H&R Block (busy, upsells). Full findings, writing rules, and the list of gaps in our current wizard are in `docs/ux-research.md`. Priority work: guided W-2 flow with an "another W-2?" question, fit check as separate yes/no screens, live estimate, numbered print-and-mail steps.

## Verification (2026-11-05)

An independent reviewer checked the 2025 rules against IRS sources: almost every figure matches. One real bug was found and fixed (surviving spouse standard deduction add-on). Details and the list of unverified items are in `docs/verification-2025.md`. A person who knows tax still has to do a second check.

## Before-account sessions and the W-2 replica (2026-11-05)

A visitor with no account has a server-side **browser session**: table `browser_session` (token hash only, `ExpiresTimestamp` 30 days sliding, jsonb `Answers`, nullable `UserAccountId`/`ClaimedTimestamp`) and `browser_session_w2` (jsonb `Parsed`, a `StoredW2`). The browser keeps the random token in localStorage (`taxapp.browser-session`) and sends it as header `X-Browser-Session`; a different browser or device is a different session. Routes are in `BrowserSessionController` (`api/v1/browser-session`): create (rate limited), get, `answers`, `w2/read` (parses a PDF, rate limited, needs a live session), `w2` create/delete, `claim` (needs the account token; after it only that account can see the session and it is read-only). `AccountService.Delete` removes the account's sessions.

**Social Security numbers are never read out, shown or kept before the print step.** `W2ImportService.WithoutSsn` drops the SSN (and last four) from every parse result on the server, `StoredW2`/`BrowserSessionW2CreateModel` have no SSN property (a test fails if one is added), the replica page (`shared/w2/w2-replica.component.ts`) shows `***-**-****`, and the filer types the number on the print step. **The uploaded file is never stored** (decision 2026-11-05: an earlier plan for a `Document` table holding the PDF was dropped because a W-2 shows the full SSN). Do not add file storage back without encryption and a new decision.

Clean-up of expired unclaimed sessions is not written yet (`ExpiresTimestamp` and `CreatedTimestamp` are the keys). Photos of a W-2 are not read yet: the person types them into the replica (an in-browser OCR such as Tesseract.js is the planned way, so the image never leaves the phone).

### Deviations from `C:\code\standards` (do not fix these back without a decision)
- No `[HasPermission]`/`[HasPermissionSkipValidate]`: this app has no permission system, controllers use `[Authorize(Roles = Account)]` or `[AllowAnonymous]` per action. Existing controllers use primary constructors; the new `BrowserSessionController` uses a classic one.
- No committed `swagger.json`/generated client yet (see the website gaps), so the website client is hand-written.
- No `TestBase`/`*ControllerIT` yet: the session service was verified by hand against Postgres (create, answers, W-2 save, claim, other-account 404, edit after claim refused, 401 without a token) but has no automated service or API test.
- `Nullref.TaxApp.MockData` could not be built in the cloud copy (it embeds `../mock-returns`); its purge now also deletes the two session tables, unbuilt.
