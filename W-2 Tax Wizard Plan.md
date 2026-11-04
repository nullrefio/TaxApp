# W-2 Tax Wizard Plan

Nov 4, 2026 · @Chris Davis

## Scope

Version 1 prepares a paper Form 1040 for tax year 2026 (filed in early 2027) for households whose only income is W-2 wages: one W-2 per person, filing Single, Head of household or Married filing jointly, taking the standard deduction. Anyone else is stopped at the first step, told which forms their situation needs, and pointed to IRS Free File or a VITA site. Electronic filing is out of scope by decision, because it requires registering with the IRS as an e-file provider; the end result is always a PDF the filer prints, signs and mails.

| Area | Supported in v1 |
| --- | --- |
| Filing status | Single, Head of household, Married filing jointly |
| Income | W-2 box 1 wages, one W-2 per person (two for a joint return) |
| Deductions | Standard deduction with the age 65 / blind add-ons; non-itemizer cash charitable deduction (new for 2026); Schedule 1-A tips, overtime and senior deductions |
| Credits | Child Tax Credit, Credit for Other Dependents, refundable Additional Child Tax Credit (Schedule 8812) |
| Payments | W-2 box 2 federal withholding |
| Output | Filled Form 1040 + Schedule 1-A + Schedule 8812 as a printable PDF, with mailing instructions |
| Accounts | Email and password sign-in; one saved return per account per tax year, kept until the filer deletes it |

**The eligibility gate.** Each item below is one checkbox on the first screen, plus automatic checks on the W-2 itself. Any hit ends the session with the named form and a referral.

| Situation | What it would need | Checked on |
| --- | --- | --- |
| Interest, dividends, unemployment, Social Security, retirement withdrawals, 1099-NEC/K, rental, crypto or gambling income | Schedules 1, B, C, D, E | Gate screen |
| More than one W-2 for the same person | Schedule 3 (excess Social Security) | Gate screen |
| Someone can claim you as a dependent | Dependent standard deduction worksheet | Gate screen |
| Married filing separately, or qualifying surviving spouse | Different tables and rules | Gate screen |
| Not a U.S. citizen or resident all year | Form 1040-NR or dual-status return | Gate screen |
| Marketplace health insurance (Form 1095-A) | Form 8962 | Gate screen |
| HSA, IRA, student loan interest or educator expenses | Schedule 1 Part II, Form 8889 | Gate screen |
| Child or dependent care costs | Form 2441 | Gate screen |
| Tuition you want a credit for | Form 8863 | Gate screen |
| Itemizing | Schedule A | Gate screen |
| Interest on a new-vehicle loan | Schedule 1-A Part IV | Gate screen |
| Estimated tax payments or prior-year refund applied | Form 1040 line 26 | Gate screen |
| W-2 box 8 allocated tips | Form 4137 | W-2 entry |
| W-2 box 10 dependent care benefits | Form 2441 | W-2 entry |
| W-2 box 13 statutory employee | Schedule C | W-2 entry |
| W-2 box 12 code W, A, B, M, N or any code not on the allow-list | Form 8889 or Schedule 2 | W-2 entry |

The Earned Income Tax Credit and the Saver's Credit are not calculated in v1. Lower-income households lose real money without the EITC, so the results page warns them and links the IRS EITC Assistant; adding it is phase 6.

## Wizard flow

Filers create an account first, then work through seven screens, each saved to their return as it is finished, so they can stop and come back on any device. A running refund or amount-owed estimate sits in the header from step 4 on. SSNs and bank numbers are asked last, on the print step.

1. **Check fit.** The gate checklist from Scope, grouped as income, household situations, and deductions and credits. "None of these apply" continues; any check shows a stop screen listing the forms needed, with links to IRS Free File and VITA.
2. **Household.**
   - Marital status at December 31, 2026: unmarried, or married filing jointly.
   - Date of birth and legal blindness for each filer. Born before January 2, 1962 counts as 65 or older for 2026.
   - Dependents: first name, date of birth, relationship, whether they have an SSN valid for work, whether they lived with you more than half the year. Links to the IRS "Whom may I claim as a dependent?" tool.
   - Unmarried with a dependent: "Did you pay more than half the cost of keeping up your home?" Yes sets Head of household.
3. **Filing status confirmation.** Shows the status the answers produced, with a one-line reason and a link to the IRS "What is my filing status?" tool.
4. **W-2s.** One card per filer laid out like the W-2: employer name, boxes 1, 2, 4, 6, 7, 8, 10, 12a to 12d (code + amount), 13 statutory employee, 14b tipped occupation code. Inline checks: box 2 not above box 1; box 4 near 6.2% and box 6 near 1.45% of wages; box 8, box 10, box 13 or a blocked box 12 code stops the wizard with the reason.
5. **Extras.** Cash gifts to charity (capped at $1,000, or $2,000 joint). Reminders when box 12 shows code TP (qualified tips, needs the box 14b occupation code) or TT (qualified overtime).
6. **Review.** Refund or amount owed in large type, then every Form 1040 line with its value, and the Schedule 1-A and 8812 figures. Each value expands to show how it was computed. The EITC warning appears here when it applies.
7. **Print and mail.** Names, SSNs, address, optional direct-deposit routing and account numbers. Generates the filled PDF. Checklist: both spouses sign and date; attach W-2 Copy B to the front; attach schedules; pay a balance through IRS Direct Pay or by check with Form 1040-V; mail to the IRS address for your state and payment status by April 15, 2027.

## Tax rules for tax year 2026

The engine implements about a dozen Internal Revenue Code provisions. Every number below lives in a per-year rules file, never in code, so next year is a data change. Figures are from [Rev. Proc. 2025-32](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf) and the IRS page on the [2025 tax law's new deductions](https://www.irs.gov/newsroom/working-families-tax-cuts-individuals-and-workers).

| Rule | 2026 value | Code |
| --- | --- | --- |
| Standard deduction | $16,100 single, $32,200 joint, $24,150 head of household | §63(c) |
| Additional deduction, age 65+ or blind | $2,050 per condition unmarried, $1,650 per condition married | §63(f) |
| Child Tax Credit | $2,200 per child under 17 with an SSN; reduced $50 per $1,000 (or part) of AGI over $200,000 / $400,000 joint | §24 |
| Credit for Other Dependents | $500 per other dependent, same phase-out | §24(h) |
| Additional Child Tax Credit (refundable) | Up to $1,700 per child, limited to 15% of earned income over $2,500; with 3+ children, the larger of that or Social Security + Medicare withheld | §24(d) |
| Qualified tips deduction | Up to $25,000; reduced above $150,000 / $300,000 joint; W-2 box 12 code TP + box 14b occupation code | §224 |
| Qualified overtime deduction | Up to $12,500, $25,000 joint; same phase-out; box 12 code TT (premium half only) | §225 |
| Senior deduction | $6,000 per filer 65+; reduced 6% of AGI over $75,000 / $150,000 joint | §151(d)(5) |
| Non-itemizer charitable deduction | Cash gifts up to $1,000, $2,000 joint; starts in 2026 | §170(p) |

**Tax rate schedule, 2026** (top of each bracket, taxable income):

| Rate | Single | Married filing jointly | Head of household |
| --- | --- | --- | --- |
| 10% | $12,400 | $24,800 | $17,700 |
| 12% | $50,400 | $100,800 | $67,450 |
| 22% | $105,700 | $211,400 | $105,700 |
| 24% | $201,775 | $403,550 | $201,750 |
| 32% | $256,225 | $512,450 | $256,200 |
| 35% | $640,600 | $768,700 | $640,600 |
| 37% | above | above | above |

Taxable income under $100,000 must use the IRS Tax Table, not the formula: rows are $50 wide (narrower under $3,000) and the tax is computed on each row's midpoint, so the two methods differ by a few dollars. The engine generates the table from the schedule and checks it against the published table once the 2026 Form 1040 instructions come out.

## Where the rules come from

The IRS publishes no machine-readable rules for Form 1040, so the rules file is transcribed by hand from a short, fixed list of IRS documents. Each document is downloaded into the repo once per tax year and every figure in `TaxYear2026.json` cites the document and line it came from. Because the eligibility gate turns away anything beyond plain W-2 wages, nine documents cover the whole app; Schedules 1, 2, 3, A, B, C and the rest are never needed.

| Document (irs.gov file) | What the app takes from it | When it is final for 2026 |
| --- | --- | --- |
| [Rev. Proc. 2025-32](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf) (`rp-25-32.pdf`) | Brackets, standard deduction, age 65 and blind amounts, Child Tax Credit amounts | Published October 2025 |
| Form 1040 (`f1040.pdf`) | The fillable PDF and its field names | Draft in the fall, final December to January |
| Instructions for Form 1040 (`i1040gi.pdf`) | Line-by-line rules, filing status and dependent tests, the Tax Table, the Credit Limit Worksheet, rounding | January |
| Schedule 1-A and its instructions | Tips, overtime and senior deductions, their phase-outs and worksheets | December to January |
| Schedule 8812 and its instructions (`f1040s8.pdf`, `i1040s8.pdf`) | Child Tax Credit, Credit for Other Dependents, Additional Child Tax Credit | December to January |
| General Instructions for Forms W-2 and W-3 (`iw2w3.pdf`) | What every W-2 box and box 12 code means, including the new TP and TT codes; drives the gate's box checks | Fall |
| Publication 501 (`p501.pdf`) | Filing status, dependents, who must file | December |
| Publication 17 (`p17.pdf`) | Plain-language cross-check for the golden returns | January |
| "Where to File" page for Form 1040 | Processing-center address per state, with and without payment | Updated each season |

**How the documents get into the repo**

1. `docs/irs-sources/2026/` at the repo root (outside `src/`) holds the downloaded files and a `manifest.json`: document name, URL, the revision date printed on it, download date, SHA-256, and draft or final.
2. `tools/fetch-irs-sources.ps1`, run by a developer, re-downloads every file in the manifest and reports which ones changed since the last run. The app never fetches anything from the IRS at runtime.
3. A developer transcribes figures into `TaxYear2026.json`, each with a `source` such as "i1040gi.pdf, Line 16 Tax Table". A rules test pins every figure, and a second person checks the JSON against the PDFs before merge.
4. The three fillable PDFs are copied from this folder into the Form slice's embedded resources, and their hashes go into the PDF tests.
5. Drafts are used to start work in the fall. The checklist under "Testing and the yearly update" swaps in the finals as they post.

**A second opinion.** The IRS open-sourced its Direct File code ([IRS-Public/direct-file](https://github.com/IRS-Public/direct-file)), including the Fact Graph that encodes these same W-2 rules as declarative facts ([IRS-Public/fact-graph](https://github.com/IRS-Public/fact-graph)). It is useful for checking how the IRS itself reads a rule when writing a step or a golden return. It is not a dependency: the repo is archived, says it should not be used in production, and covers tax year 2024, before the 2025 law's new deductions.

## Solution architecture

TaxApp is built like LocumTenens: a `Nullref.TaxApp` platform in `C:\code\TaxApp\src` with a PostgreSQL data layer, a feature-sliced service layer, a REST API and an Angular website, all following `C:\code\standards\standards.md`. Filers sign in and their return saves as they go; the tax calculation stays a pure library that the service layer calls.

| Project | Holds |
| --- | --- |
| `Nullref.TaxApp.Domain.Types` | Every `…Constants` enum (`FilingStatusConstants`, `FilerRoleConstants`, `TaxReturnStatusConstants`, `Box12CodeConstants`, `DependentRelationshipConstants`, `UsStateConstants`, `GateReasonConstants`, `PermissionConstants`) and `DatabaseConstantValues.CollationName`. No dependencies |
| `Nullref.TaxApp.Infrastructure` | No EF: `PasswordHasher`, `PasswordPolicy`, `SecureToken`, `JwtSettings`, `SecretProtector` (AES-GCM for SSNs and bank numbers), the PII-masking Serilog policy, `[AutoTrim]`, `Validate()`, `StandardConfig` |
| `Nullref.TaxApp.DataStorage` | Entities in `Entity/`, mappings in `Configuration/`, `DataContext`, `DataContextExtensions.UseTaxAppNpgsql` |
| `Nullref.TaxApp.DataStorage.Migrations` | `DataMigrationContext`, the design-time factory, the migrations and the runner `Program` |
| `Nullref.TaxApp.TaxEngine` | The pure calculation pipeline and the embedded per-year rules (`Rules/TaxYear2026.json`). References Domain.Types only: no EF, DI, clock or I/O |
| `Nullref.TaxApp.DataStorage.Services.Core` | `Features/<Feature>/{Models,Services,Utilities}`, `ServiceBase`, `IServiceConfiguration`, PDF filling. The CQRS generator runs here |
| `Nullref.TaxApp.MockData` | `MockDataSeeder`: demo accounts and sample returns. Class library only |
| `Nullref.TaxApp.MockData.TestHarness` | Console app that purges and reseeds a real PostgreSQL database |
| `Nullref.TaxApp.WebsiteApi` | REST API: ASP.NET Core, v1, Swagger, MediatR, JWT |
| `Nullref.TaxApp.Website` | Angular 22 wizard (standalone components, signals), `ng-openapi-gen` client. An npm project, not in the `.slnx` |
| Test projects | `Infrastructure.Tests`, `TaxEngine.Tests`, `DataStorage.Services.Core.Tests`, `WebsiteApi.Tests`, `WebsiteApi.ValidatorTests`, each beside the project it covers |

Dependency order: Domain.Types ← Infrastructure ← DataStorage ← DataStorage.Services.Core ← WebsiteApi, with TaxEngine (Domain.Types only) ← Services.Core, Migrations ← DataStorage, MockData ← DataStorage + Infrastructure, and TestHarness ← MockData. `src/` also holds `TaxApp.slnx`, `global.json`, `Directory.Packages.props`, `nuget.config`, `.editorconfig`, `AGENTS.md` and a pointer `CLAUDE.md`; the repo root holds `.gitattributes` and the `rebuild-db.bat` / `reset-db.bat` scripts.

```mermaid
flowchart TD
    web["Nullref.TaxApp.Website<br/>Angular wizard; client generated from swagger"]
    api["Nullref.TaxApp.WebsiteApi<br/>Thin controllers, JWT, rate limits, PII-safe logs"]
    svc["Nullref.TaxApp.DataStorage.Services.Core<br/>Account, TaxReturn, W2, Calculation, Form slices"]
    eng["Nullref.TaxApp.TaxEngine<br/>9 pure steps, embedded rules"]
    data["Nullref.TaxApp.DataStorage<br/>Entities, DataContext"]
    pdf["IRS fillable PDFs<br/>1040, Sch. 1-A, Sch. 8812"]
    pg[("PostgreSQL<br/>SSNs encrypted by the app")]
    tools["Migrations, TestHarness<br/>Schema and demo data"]
    web -->|JSON + JWT over HTTPS| api
    api -->|one mediator.Send per action| svc
    svc -->|Calculation slice| eng
    svc --> data
    svc -->|Form slice fills| pdf
    data --> pg
    tools --> pg
```

Calls run one way, top to bottom; Domain.Types and Infrastructure sit under every .NET project.

**Deviations from the standard**, each recorded in `src/AGENTS.md` with a "do not fix this back" note:

| Standard | TaxApp does | Why |
| --- | --- | --- |
| §7 tenancy | Single-tenant (`ContextBase`), as LocumTenens | One public site, one database |
| §11 `ReadSecondary()` | Not used | No read replica |
| §22 background work | None in v1 | Nothing runs on a schedule yet |
| §1 project set | Adds `TaxEngine` outside `IModel` and DI | The engine must run and be tested with no host or database |
| Lookup data as seeded rows | Tax figures are embedded JSON in `TaxEngine`, not tables | They are law tied to a code release, not data anyone edits |

## Data layer

PostgreSQL stores accounts and their returns. SSNs and bank numbers are encrypted by the application before they reach the database, and filled PDFs are never stored. The data layer follows §3–6 as LocumTenens applies them: snake_case names, `ci_collation`, lazy loading off, `DbEntity` alias, jsonb through `PropertyJson`, one `InitialCreate` migration until launch, history table `__ef_migration`.

| Entity | Main columns | Notes |
| --- | --- | --- |
| `UserAccount` | `Email`, `PasswordHash`, `IsEmailVerified`, `CreatedTimestamp`, `LastLoginTimestamp` | Unique email; the only sign-in type |
| `AccountToken` | `UserAccountId`, `Kind` (password reset, email verification), `TokenHash`, `ExpiresTimestamp`, `UsedTimestamp` | Only the hash is stored (§21) |
| `TaxReturn` | `UserAccountId`, `TaxYear`, `Status` (draft, ready, printed), `FilingStatus`, `EligibilityAnswers` (jsonb), `CharitableCashGifts`, address columns, encrypted routing and account numbers, `CreatedTimestamp`, `UpdatedTimestamp` | One per account per tax year (unique composite) |
| `Filer` | `TaxReturnId`, `Role` (primary, spouse), name, `DateOfBirth`, `IsBlind`, `SsnEncrypted`, `SsnLast4`, `Occupation` | One or two per return |
| `Dependent` | `TaxReturnId`, name, `DateOfBirth`, `Relationship`, `MonthsLivedWithFiler`, `HasWorkValidSsn`, `SsnEncrypted`, `SsnLast4` | |
| `W2` | `TaxReturnId`, `FilerId`, `EmployerName`, `EmployerEin`, boxes 1 to 10, `IsStatutoryEmployee`, `Box14bOccupationCode` | One per filer in v1 (unique `FilerId`) |
| `W2Box12Entry` | `W2Id`, `Code`, `Amount` | Up to four per W-2 |
| `ReturnCalculation` | `TaxReturnId`, `CalculatedTimestamp`, `RulesVersion`, `InputHash`, `Lines` (jsonb), `RefundAmount`, `AmountOwed` | The snapshot the review screen showed. The PDF prints from it; an `InputHash` mismatch marks it stale |

- **Entity rules (§3, §4).** `Nullref.Common.ModelBases` bases, `[PrimaryKeyExtended(clustered: false)] Guid Id { get; internal set; }`, nested `MaxLengthValues`, `MaxLength` on every string, `[Required]` on value types, `[Indexed]` on every foreign key, `[EnumConstraint]` on enums, money as `decimal` with `[Precision(12, 2)]`. Relationships and `PropertyJson` live in `Configuration/`; no `HasData`, no `ToTable`. The two unique composites stay fluent `HasIndex`, for the package bug LocumTenens records as its deviation 2.
- **Delete cascades** from `UserAccount` to `TaxReturn` to every child, so deleting an account removes all of its data in one `SaveChangesAsync`.
- **Encryption.** `SecretProtector` encrypts with AES-GCM under a key from `DataProtection:Key` (environment variable, never in a settings file), prefixed with a key id so the key can rotate. Models only ever carry `SsnLast4`; the full value is decrypted inside the Form service while it builds the PDF, and nowhere else.
- **Seed data (§23).** `MockDataSeeder` creates demo accounts sharing one documented password and sample returns built from the golden-return households. Seeded SSNs start with 9, a range never issued as an SSN. `smallTest: true` gives the test projects a minimal fixture.

## Service and API layers

Each feature is a slice in `DataStorage.Services.Core` with a matching controller in `WebsiteApi`; every controller action is one `_mediator.Send` (§14, §15). Return-scoped routes nest under `/api/v1/tax-return/{taxReturnId}`.

| Feature | Service methods | Routes and actions |
| --- | --- | --- |
| Account | `Create`, `Login`, `Get`, `Delete`; `IPasswordResetService.Create`, `Update` | `POST /account` `CreateAccount`, `POST /account/token` `CreateToken`, `GET /account` `GetAccount`, `DELETE /account` `DeleteAccount`, `POST` / `PUT /account/password-reset` (`…NoReturn`, 204 whether or not the email exists) |
| TaxYear | `Get(taxYear)` | `GET /tax-year/{taxYear}` `GetTaxYear` |
| TaxReturn | `Get(query)` paged, `Find(id)`, `Create`, `Update`, `Delete` | `GET`, `POST /tax-return`; `GET`, `PUT`, `DELETE /tax-return/{taxReturnId}` |
| Eligibility | `Update(taxReturnId, answers)` returns stop reasons and forms needed | `PUT …/eligibility` `UpdateEligibility` |
| Filer | `Update(taxReturnId, filers)` | `PUT …/filer` `UpdateFiler` |
| Dependent | `Create`, `Update`, `Delete` | `POST …/dependent`; `PUT`, `DELETE …/dependent/{dependentId}` |
| W2 | `Create`, `Update`, `Delete` | `POST …/w2`; `PUT`, `DELETE …/w2/{w2Id}` |
| Calculation | `Create(taxReturnId)` runs the engine and saves the snapshot; `Find(taxReturnId)` returns the latest | `POST …/calculation` `CreateCalculation` (201); `GET …/calculation` `GetCalculation` |
| Form | `Create(taxReturnId)` builds the PDF from the current calculation | `POST …/form` `CreateForm`, a `FileStreamResult` |

- **Ownership.** Every return-scoped method loads the return where `UserAccountId == _userContextService.UserId` and ends in `.ThrowIfNotFoundAsync(...)`, so another account's return is a 404: existence stays confidential, recorded in `AGENTS.md` per §17.
- **Writes** follow §12: `Validate()` first, one `SaveChangesAsync`, and any change to inputs sets the return back to draft and leaves the saved calculation stale.
- **Permissions** follow §21: `PermissionConstants` (`ReturnView`, `ReturnEdit`, `AccountManage`), `[HasPermission]` on every action. Sign-up, sign-in, password reset and tax-year figures are `[AllowAnonymous]` + `[HasPermissionSkipValidate]` + `[EnableRateLimiting("anonymous")]`.
- **Models** follow §9: `AbstractValidatableModel, IModel`, `[Required]` on value types, `[EnumDataType]`, NodaTime `LocalDate` with `[LocalDateRange]`, `[ReadOnly(true)]` outputs, `MaxLength` from the entity constants, money as `decimal` with `[Range]`. SSNs are write-only: `FilerUpdateModel.Ssn` is checked by `[RegularExpression]`, and `FilerModel` returns `SsnLast4`.
- **Engine mapping.** `Features/Calculation/Utilities/Extensions.cs` maps the return loaded with `WithTaxReturnIncludes()` to the engine's `ReturnInput`, and the worksheet back to a `ReturnCalculation` row (§10).
- **Logging** follows §19, with request logging that never records bodies and a destructuring policy that masks SSN, routing and account properties.
- **Ports.** One uncommon API port and one website port, recorded in the root `AGENTS.md`; the Angular dev-server proxy reads the API port from one setting (§26).

## Website

`Nullref.TaxApp.Website` is an Angular 22 app in `src/`, built to §26 and laid out like HireHub's front end: standalone components, `inject()`, signals, selector prefix `app-`. It is an npm project with its own toolchain, outside `TaxApp.slnx`, so `npm run verify` is its build gate.

- **API client.** `ng-openapi-gen` generates `src/app/api` from the committed `swagger.json`. `npm run generate` reads the live API; `npm run generate:check` compares against the committed contract and is the first step of `verify`. Nobody edits the generated code.
- **Routes.** One lazy `loadComponent` route per wizard step under `/return/:taxReturnId/` (`fit`, `household`, `status`, `w2`, `extras`, `review`, `print`), plus `/sign-up`, `/sign-in`, `/reset-password` and `/returns`. An auth guard covers everything under `/return`; a step guard sends a filer to the first unfinished step.
- **State.** A `ReturnDraftStore` service holds the open return in signals, with `computed` values for the header estimate. Components read the store; only the store calls the generated API services. Each step saves when the filer presses Next, and the estimate refreshes from `POST …/calculation` once W-2s exist.
- **Auth.** One `AuthService` holds the token. One HTTP interceptor adds it and handles 401 and 403 by signing out and routing to sign-in.
- **Forms.** Reactive forms. The W-2 card is laid out like the paper W-2, with box numbers as labels. Field errors from a 400 or 422 map back onto their controls. SSN fields are masked and never shown again after saving; the page shows the last 4 digits.
- **Print step.** Calls `POST …/form`, opens the returned PDF in a new tab for printing, and offers it as a download. The mailing checklist and address sit on the page beside it.
- **Subscriptions** end in `takeUntilDestroyed`; the `async` pipe or signals are preferred, which need neither.
- **Styling.** Design tokens as CSS custom properties on `:root`, overridden under `[data-theme='dark']`; components use `var(--color-*)` only, never hex values. Return status shows through one `StatusChip` component.
- **Ports.** `ng serve` pinned to a fixed, uncommon port; `proxy.conf.json` reads the API port from one setting; the API's CORS allow-list holds exactly that origin.
- **Tooling.** TypeScript `strict`, ESLint 9 flat config, Prettier, Vitest with `autoSpy` test doubles (not Jasmine or Karma), Playwright end to end, path aliases `@app`, `@shared`, `@core` and no barrel files. `npm run verify` runs the contract check, lint, tests and a production build.

## Calculation engine

The engine is a fixed sequence of small steps that each fill a few Form 1040 lines from earlier lines and the year's rules. Every line it writes records how it got there, and that record becomes the review screen's "how was this computed" text.

**Shape**

- `ReturnCalculator.Calculate(ReturnInput input, TaxYearRules rules)` returns a `ReturnWorksheet`. It is a pure function: the same input and rules always give the same output, so it needs no mocks or database to test.
- The engine's own input types are plain records in `TaxEngine`. The Calculation slice maps the saved return to them and saves the worksheet as a `ReturnCalculation` row, in `Features/Calculation/Utilities/Extensions.cs` (§10).
- `ReturnWorksheet` holds each line as `(TaxFormConstants form, string line, decimal amount, string explanation)`, keyed by a stable line id such as `F1040.L15`. Printed line numbers come from the year's field map, because the 2026 forms are still drafts.
- A step is a `sealed class` implementing `ICalculationStep` with `Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)`. Steps never read lines that a later step writes; a unit test checks the order.
- Every amount is `decimal`. Each line is rounded to whole dollars with `MidpointRounding.AwayFromZero` as it is written, the way the IRS instructions round.
- A rule the engine can't apply throws `RuleNotSupportedException` with the gate reason. The service turns it into a 422 through `ModelErrorCollection.ThrowError`, so a gate miss stops the return instead of printing a wrong one.

**Steps, in order**

1. **Income.** Line 1a wages = sum of W-2 box 1; line 9 total income; line 11 adjusted gross income (no adjustments in scope).
2. **Standard deduction.** Base amount for the filing status, plus $2,050 or $1,650 per age-65 and blind box checked.
3. **Schedule 1-A.** Modified AGI (equal to AGI in scope), then the tips deduction (box 12 code TP, needs a box 14b code), overtime deduction (code TT) and senior deduction, each capped and phased out separately. Total to Form 1040.
4. **Charitable deduction.** Non-itemizer cash gifts, capped at $1,000 or $2,000 joint.
5. **Taxable income.** Total deductions, then taxable income (never below zero).
6. **Tax.** IRS Tax Table under $100,000 (computed on each $50 row's midpoint), the rate schedule above.
7. **Schedule 8812.** Child Tax Credit and Credit for Other Dependents, phased out above $200,000 / $400,000; nonrefundable part limited by tax; Additional Child Tax Credit from the 15% earned-income formula, capped at $1,700 per child.
8. **Total tax.** Tax minus nonrefundable credits.
9. **Payments and result.** W-2 box 2 withholding plus the refundable credit; the larger of payments and total tax gives the refund or amount owed.

**Rules data.** `TaxYear2026.json` is the only place a dollar amount, rate or threshold appears. `ITaxYearRulesProvider` loads it once at startup, validates it (brackets ascending, every required key present) and fails fast if it doesn't. Each figure carries its source in a `source` field ("Rev. Proc. 2025-32 §4.14"), so a reviewer can check the file against the IRS without opening code. Adding tax year 2027 is a new JSON file plus a new field map, unless the law adds a new line, which needs a new step.

## Form output and mailing

The app fills the IRS's own fillable PDFs instead of drawing its own forms. That avoids the IRS approval process for substitute forms and means the printout is exactly what the processing center expects.

- **Source PDFs.** Form 1040, Schedule 1-A and Schedule 8812, downloaded from irs.gov once per tax year, checked into the repo with their SHA-256, and never fetched at runtime.
- **Field map.** A per-year JSON file maps each engine line id (`F1040.L15`) to the PDF's AcroForm field name. A test opens each PDF and fails if any mapped field is missing, so a renamed field breaks the build, not a taxpayer's return.
- **What gets filled.** Header (names, SSNs, address, filing status box), the age 65 and blind boxes, dependent rows with the CTC or ODC box, every line from the saved calculation, and direct-deposit numbers when given. Whole dollars only.
- **What stays blank.** Signatures and dates, which must be in ink.
- **Packet order.** Form 1040, then the schedules in their attachment-sequence order, flattened into one PDF so nothing shifts when printed.
- **Mailing sheet.** A last page, not sent to the IRS: the processing-center address for the filer's state and whether a payment is enclosed, a sign-and-attach checklist, the April 15, 2027 deadline, and Direct Pay or check-with-1040-V instructions. Addresses come from the IRS "Where to file" table, stored per year in the rules data.
- **Not stored.** The PDF is built in memory from the saved calculation for each request and streamed to the browser. A stale calculation (inputs changed since) is refused with a 422 asking the filer to review again.

## Testing and the yearly update

Correct returns are proven by a library of worked households whose every line is checked by hand against the IRS worksheets, plus a full comparison with the published Tax Table. Tests follow §24: xUnit, Moq only where a fake won't do, `Method_Scenario_Expected` names, Arrange / Act / Assert, `_sut`.

| Layer | Project | What it proves |
| --- | --- | --- |
| Engine steps | `TaxEngine.Tests` | Each step alone, at its edges: phase-out start and end, caps, $0 income, the $2,500 ACTC floor, 3+ children, every filing status |
| Golden returns | `TaxEngine.Tests/Scenarios` | 40 or more households as JSON fixtures, each with every expected line. Expected values are worked by hand on the IRS worksheets and reviewed by a second person, never copied from engine output |
| Tax Table | `TaxEngine.Tests` | The generated table equals the IRS's published 2026 Tax Table on all rows under $100,000, for every filing status |
| Rules data | `TaxEngine.Tests` | `TaxYear2026.json` loads, brackets ascend, every key is present, and each figure matches a test that states the Rev. Proc. value |
| Infrastructure | `Infrastructure.Tests` | `SecretProtector` round-trips, rejects a tampered value and reads values under a rotated key; password hashing; the masking policy |
| Services | `DataStorage.Services.Core.Tests` | `TestBase` with a fresh InMemory `DataContext` per test seeded by `MockDataSeeder` small mode; ownership (another account's return is 404), stale calculations, cascade delete, gate reasons, the 422 path; no SSN in captured logs; every context builds |
| PDF | `DataStorage.Services.Core.Tests` | Every mapped field exists in the checked-in IRS PDF, the PDF hash matches, and a golden return's filled form reads back the expected values |
| API | `WebsiteApi.Tests` (`*ControllerIT`) | Each endpoint through `CustomWebApplicationFactory`, a 401 test per IT class, a 429 test on the anonymous routes, `ServiceInstallerTests` and `ApiSpecTest` |
| Conventions | `WebsiteApi.ValidatorTests` | The §25 table, written with `Nullref.Common.FluentReflection` |
| Postgres | Manual, before release | Migrations apply to an empty database and the TestHarness seeds it: the InMemory provider can't prove SQL translation or collation, so this is recorded in `AGENTS.md` as verified or not |
| Website | `Website` | Vitest with autoSpy doubles for components, the store and step logic; Playwright for sign-up, single, joint with children, and a gate stop |

Three assertion rules from §24 matter most here: never loosen an expected value to make a test pass, never take an expected value from the engine, and fail any scenario whose lines are all zero.

**Yearly update** (each October to January, for the next tax year)

- [ ] When the Rev. Proc. for the new year is published (October): copy the rules file, update every figure and its `source`, and run the rules tests.
- [ ] Check for new law: any new deduction or credit gets a new step and new scenarios.
- [ ] When the draft forms post: check line moves and add or rename steps' line ids.
- [ ] When the final forms post (December to January): download the PDFs, record their hashes, rebuild the field maps, and run the PDF tests.
- [ ] When the Form 1040 instructions post: run the Tax Table comparison and rework the golden returns that changed.
- [ ] Update the mailing addresses from the IRS "Where to file" page.
- [ ] Update `src/AGENTS.md` and the verification status before release.

## Build phases and effort

One engineer can ship v1 in about 9.5 weeks, which lands around mid-January 2027 if work starts now: tight against the filing season opening in late January. Phase 5 also can't finish until the IRS posts the final 2026 forms, whatever the pace of the rest.

| Phase | Scope | Effort | Done when |
| --- | --- | --- | --- |
| 1. Platform and data layer | §28 "New platform" checklist: `src/` with `TaxApp.slnx`, `Directory.Packages.props`, `.editorconfig`, every project, the entities, `DataContext`, `InitialCreate`, migrations runner, MockData and TestHarness, API host with JWT, convention tests, `AGENTS.md` files, the Angular shell with the generated client | 1 week | `dotnet build` and `dotnet test` pass from `src/`; migrations and seeding run against local Postgres |
| 2. Rules and engine | `TaxYear2026.json`, rules provider, the nine steps, Tax Table generator, 40+ golden returns | 2.5 weeks | Every scenario passes with hand-worked values reviewed by a second person |
| 3. Services and API | Account and password reset, the return slices, encryption, calculation snapshots, PDF filling and the mailing sheet | 2.5 weeks | Service and IT tests pass; a seeded return prints a packet that reads back correctly |
| 4. Website | Sign-up and sign-in, the seven screens with autosave, gate stop screen, running estimate, review with explanations, print step | 2.5 weeks | Playwright runs pass for sign-up, single, joint with children, and a gate stop |
| 5. Verify and harden | Final 2026 forms and instructions: field maps, Tax Table comparison, golden returns; security review of the SSN path and key handling; accessibility pass | 1 week | All tests pass against final forms; three real-world returns match a paid product to the dollar |
| 6. Later | Earned Income Tax Credit, Saver's Credit, two W-2s per person (Schedule 3 excess Social Security) | 2 to 3 weeks | Same bar as phases 2 and 5 for the new lines |

The estimate assumes the `Nullref.*` packages and reference repos are ready to copy from, and that someone other than the builder can hand-check the golden returns. Without that reviewer, add a week to phase 2.

## Risks and open questions

The largest risk is a wrong return, which the taxpayer pays for in penalties and interest; most of the plan's testing budget goes there.

| Risk | Mitigation |
| --- | --- |
| The 2026 Form 1040, Schedule 1-A and Schedule 8812 are still drafts; line numbers and PDF field names change each year | Map PDF fields per tax year in data; re-verify every mapping when final forms post (usually December to January) |
| Tips and overtime phase-out rounding is not yet confirmed against final Schedule 1-A instructions | Isolate it in one rule with its own tests; confirm before launch |
| Excluding the EITC turns away, or underpays, many of the households this app targets | Warn on the review screen with a link to the IRS EITC Assistant; build it in phase 6 |
| The database holds SSNs, dates of birth, wages and bank numbers: a breach exposes them | Application-level AES-GCM with the key outside the database; only last-4 in models and logs; full values decrypted only to build the PDF; managed Postgres with encryption at rest and TLS; account deletion removes everything |
| Fixing the 9.5-week schedule leaves no slack before filing season | Cut sign-up email verification or the Spanish version before cutting tests |
| Paper returns are slow to process | Say so on the print step, with the IRS processing-time estimate; e-file stays out of scope |
| No state return | State plainly on the first screen |

**Open questions**

- [ ] Allow two W-2s per person? It needs only the excess Social Security check (Schedule 3), and many workers change jobs mid-year.
- [ ] Is this a free public tool, a paid product, or a portfolio project? It decides hosting, support and how hard the security review must be.
- [ ] How long are returns kept after the filing season: until the filer deletes them, or purged after a set time?
- [ ] Must an email be verified before the app accepts an SSN?
- [ ] Spanish-language version from launch?
