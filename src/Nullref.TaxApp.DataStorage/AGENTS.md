# Nullref.TaxApp.DataStorage

EF Core 10 / Npgsql data layer: eight entities (`TaxReturn`, `Filer`, `Dependent`, `W2`, `W2Box12Entry`, `ReturnCalculation`, `UserAccount`, `AccountToken`), two jsonb payload classes (`EligibilityAnswers`, `CalculationLine`), entity configurations, `DataContext`, `DataContextExtensions.UseTaxAppNpgsql`.

## Conventions

- snake_case naming, `ci_collation` for text, jsonb through `PropertyJsonNeverNull`.
- `ContextBase` forces Restrict foreign keys, so deletes are explicit and child-first inside one `SaveChanges` (see `RemoveReturnTrees` in Services.Core).
- Money columns are `Precision(12, 2)`.

## Known gaps and verification status

No migration exists yet; the schema has not been created in Postgres.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.

## Phase 2 entities

`IncomeDocument` (kinds Interest, Dividends, SocialSecurity, Retirement, Unemployment, Sale) holds one row per tax form; the Sale columns are `Proceeds`, `CostBasis`, `IsLongTerm`, `BasisReportedToIrs` (default true) and `HasAdjustments`. `Filer` gained the HSA, IRA, student and `HasWorkValidSsn` (default true) columns; `Dependent` gained student, disability, `CouldBeClaimedByOther`, education and `DependentCareExpenses`; `TaxReturn` gained `StudentLoanInterest`, `EstimatedPayments`, `SpouseYearOfDeath` and the two capital loss carryovers. One migration covering all of this is still to be added.
