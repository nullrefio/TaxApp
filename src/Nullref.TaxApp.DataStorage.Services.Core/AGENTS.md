# Nullref.TaxApp.DataStorage.Services.Core

Feature services behind CQRS: Account, PasswordReset, TaxYear, TaxReturn, Eligibility, Filer, Dependent, W2, Calculation and Form. Each feature has `Services/`, `Models/` and `Utilities/`; `[QueryMethod]`/`[CommandMethod]` on the service interface generates the MediatR request.

`Features/W2Import`: `W2ImportService.Parse` wraps `IW2Parser` for the upload endpoint (size and `%PDF-` checks, parse errors as 422). No database, nothing stored. Not compiled in the cloud, and the generated query name `ParseW2ImportQuery` follows the `FindFormQuery` pattern but is unconfirmed.

`Features/W2`: a person can have several W-2s (Phase 2 wave A); the allowed box 12 codes come from the year's rules (`box12.allowedCodes`) through `ITaxYearRulesProvider`. `Features/Filer`: a filer who can be claimed as a dependent is accepted only when the filing status is single. The gate answers `HasMultipleW2PerPerson`, `CanBeClaimedAsDependent` and `HasEstimatedPaymentsOrAppliedRefund` no longer produce stops (the columns remain). `Filer` carries optional HSA columns (`HasHsa`, a 12-character monthly coverage string of 0/1/2, contributions, distributions, expenses, family-limit share, disabled); `FilerService` requires two HSAs' shares to sum to 1 and `ToEngineInput` passes them as `HsaAccounts`. `TaxReturn.EstimatedPayments` is one total for estimated payments plus any prior-year overpayment applied; the plan's per-payment `EstimatedPayment` entity is not built.

## Conventions

- A return belongs to one account: load it through `OwnedBy(_userContextService.UserId)`; someone else's return is a 404.
- `FormService` is the only place SSNs are decrypted.
- Services never take the caller as a parameter.
- See `src/AGENTS.md` for service-layer decisions and gaps.

## Known gaps and verification status

`Nullref.TaxApp.DataStorage.Services.Core.Tests` covers the pure pieces (engine-input mapping, input hash, gate stops). Service methods that need a `DataContext` are not tested yet.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.

## Phase 2 services

`IncomeDocumentService` creates and validates income documents (`ThrowIfInvalid` stops REIT or foreign-tax dividends, SSA lump sums and 1099-B sales without reported basis or with adjustments). `FilerService`, `DependentService` and `TaxReturnService` carry the HSA, retirement savings, education, care expense and carryover fields. `Calculation/Utilities/Extensions.cs` (`ToEngineInput`) maps all of it to the engine; keep it in step with the engine input records.

## Browser sessions (before an account)

`Features/BrowserSession`: `IBrowserSessionService` (`Create`, `Get`, `UpdateAnswers`, `ReadW2`, `CreateW2`, `DeleteW2`, `Claim`), `IBrowserSessionContext` (the token the API middleware read from `X-Browser-Session`), models and `Utilities/Extensions.cs`. Missing, expired, unknown and other-account sessions are all `EntityNotFoundException` so nobody learns which. A claimed session is read-only. Caps: `MaxW2PerSession` 4. `ReadW2` needs a live session and calls `IW2ImportService.Parse`, which now strips the Social Security number (`WithoutSsn`). Tests: `BrowserSessionMappingTests`, `W2ImportSsnTests` (pure); the service itself has no automated test yet (needs a `DataContext` test base).
