# Nullref.TaxApp (src)

A wizard for simple W-2-only US federal returns that produces a printable Form 1040 packet. The product plan is `C:\code\TaxApp\W-2 Tax Wizard Plan.md`; the coding rules are `C:\code\standards\standards.md`. The platform is modelled on `C:\code\locumtenens\src`. This file records what exists, what deviates from the standard, and what has not been verified.

## Layout

| Project | State |
| --- | --- |
| `Nullref.TaxApp.Domain.Types` | Written: every `...Constants` enum, `PermissionConstants` with its category mapping, `DatabaseConstantValues.CollationName` |
| `Nullref.TaxApp.Infrastructure` | Written: `AutoTrimAttribute`, `ValidatableObjectExtensions`, `HtmlUtilityExtensions`, `ConfigurationProviders/ConfigurationExtensions` (`StandardConfig`), all copied from LocumTenens with the namespace changed; plus `Security/` with `PasswordHasher`, `PasswordPolicy`, `SecureToken`, `SecretProtector`, `JwtSettings`, `DataProtectionSettings` |
| `Nullref.TaxApp.DataStorage` | Written: eight entities, two jsonb payload classes, configurations, `DataContext`, `DataContextExtensions.UseTaxAppNpgsql` |
| `Nullref.TaxApp.DataStorage.Migrations` | Written: `DataMigrationContext`, design-time factory, runner `Program`, appsettings. **No migration yet** (see gaps) |
| `Nullref.TaxApp.MockData` | Written: `MockDataSeeder` (demo1..N@example.com, shared password `DemoPassword-123`; demo1 is empty, the rest hold single / MFJ / head-of-household returns with W-2s; seeded SSNs start with 9; deterministic mulberry32; `smallTest: true` seeds 3 accounts). SSNs and bank numbers are encrypted with a checked-in throwaway key (`DemoKeyId`/`DemoKeyBase64`) — run the API with the same key to read seeded returns |
| `Nullref.TaxApp.MockData.TestHarness` | Written: console app that purges and reseeds the Postgres database in `ConnectionStrings:Default`. **Destructive** |
| `Nullref.TaxApp.Infrastructure.Tests` | Written: `SecretProtector` (round trip, nonce, tamper, wrong key, rotation), `PasswordHasher`, `SecureToken`, `PasswordPolicy` |
| `Nullref.TaxApp.DataStorage.Services.Core` | Written: `IServiceConfiguration`/`ServiceConfiguration` (adds `ISecretProtector`), `ServiceBase`, `DatabaseService` (`GetCallerAccount`), `UserContextModel`. Features written (uncompiled): Account (`AccountService`, `TokenService`, `IAccountMailer`), PasswordReset, TaxYear, TaxReturn, Eligibility, Filer, Dependent, W2, Calculation. **Form (PDF) slice not written**: it needs the IRS fillable PDFs and a PDF library, neither in the repo yet. Each service interface has its own `Features/<Name>` folder so the CommandQueryGenerator namespaces match under either reading of the standard. `IDateService`, `ICacheProvider`, `BaseUserContextService` are assumed to come from the Nullref packages (as in LocumTenens) — unverified |
| `Nullref.TaxApp.WebsiteApi` | Written: host only — `Program`, `Startup` (JSON+NodaTime, CORS from `Cors:AllowedOrigins`, JWT, `ISecretProtector` from `DataProtection`, fails fast without keys), `AppControllerBase`, `DefaultApiResponses`, response models, `ExceptionHandlerMiddleware`, `UserContextMiddleware`, `SecurityHeadersMiddleware`, MediatR/RateLimiter (`auth` policy)/Swagger installers. Controllers: `AccountController`, `TaxYearController`, `TaxReturnController` (all return-scoped routes). Authorization is `[Authorize(Roles = "Account")]`, not `[HasPermission]` (that attribute's package is not known here; `PermissionConstants` exist but are unused). Dev URL `http://localhost:5290`; copy `appsettings.Development.example.json` to `appsettings.Development.json` (gitignored). `DateService` and `MemoryCacheProvider` assumed to come from Nullref packages |
| `Nullref.TaxApp.TaxEngine` | Written: pure engine (references Domain.Types only). `Rules/TaxYear2026.json` + `TaxYearRules`, `TaxYearRulesProvider` (loads embedded JSON, validates, fails fast), `TaxYearRulesValidator`; `TaxTable` (generated from the schedule); nine `ICalculationStep`s and `ReturnCalculator`; `ReturnWorksheet` with stable `LineIds`; `RuleNotSupportedException` (carries the gate reason) and `ReturnInputException`. Rules status is `draft`. Compiled and tested in a Linux scratch copy (.NET 10.0.403): 45 tests pass |
| `Nullref.TaxApp.TaxEngine.Tests` | Written: 20 golden returns (G1-G20) whose expected values come from an independent script, not the engine, plus rules, tax-table, ordering and gate tests. **Not yet checked by a second person** (the plan requires it) and far short of the plan's 40+ |
| `Nullref.TaxApp.Forms` | Written: `PacketBuilder` (fills IRS AcroForm PDFs with PDFsharp, appends the mailing sheet, all in memory), `FieldMap`/`FieldMap2026.json` (**status "unmapped": no field names yet**), `HeaderKeys`, `WhereToFile` (**"unpopulated": no IRS addresses yet**), `FormTemplates` (templates are embedded from `Templates\2026\`, **no IRS PDFs installed**). A missing template, map entry or PDF field throws instead of printing blank |
| `Nullref.TaxApp.Forms.Tests` | Written: 8 tests against a generated fixture AcroForm (passed in the cloud build) |
| `Nullref.TaxApp.Website` | Written: Angular 22 app, all seven wizard steps, auth, `ReturnDraftStore`. **Hand-written API client** (generation needs a built API); builds, lints and 19 unit tests pass in the cloud. See its `AGENTS.md` |
| `Nullref.TaxApp.DataStorage.Services.Core.Tests` | Written but **never compiled**: pure-logic tests only (`PacketDataBuilder`, `ToEngineInput`, input hash, gate stops). Database-backed service tests and the first migration are not started |
| `Nullref.TaxApp.WebsiteApi.ValidatorTests` | Written but **never compiled**: eight plain-reflection convention tests (deviation from FluentReflection, see its `AGENTS.md`) |

Dependency order: Domain.Types <- Infrastructure <- DataStorage <- DataStorage.Services.Core <- WebsiteApi, with TaxEngine (Domain.Types only) <- Services.Core, Migrations <- DataStorage.

## Commands

From `src/`: `dotnet build` and `dotnet test`. Nothing has been built yet.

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

- Nothing here has been compiled or run.
- No migration has been generated: it needs `dotnet ef`, which was not available. The model uses `PropertyJsonNeverNull`, `[EnumConstraint]`, `[Precision]` and `[ModelIgnore]` from `Nullref.EFCore.Extensions`; their namespaces are assumed to be covered by the two `Nullref.EFCore.Extensions` global usings in `DataStorage/GlobalUsings.cs`, as in LocumTenens. A build will confirm.
- `[ModelIgnore]` is used on `EligibilityAnswers` and `CalculationLine` as the standards describe, but LocumTenens was not checked for an example of it.
- `Directory.Packages.props` holds the LocumTenens versions minus its integration packages. `Nullref.Common.FluentReflection` (named in the standards for convention tests) is not in LocumTenens' file and is not added; add it with a version from `C:\code\nullref-nuget` when the convention test project is written.
- `.editorconfig` and `nuget.config` are copied from LocumTenens; the feed is `C:\code\nullref-nuget`.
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

