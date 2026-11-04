# Nullref.TaxApp.DataStorage

EF Core 10 / Npgsql data layer: eight entities (`TaxReturn`, `Filer`, `Dependent`, `W2`, `W2Box12Entry`, `ReturnCalculation`, `UserAccount`, `AccountToken`), two jsonb payload classes (`EligibilityAnswers`, `CalculationLine`), entity configurations, `DataContext`, `DataContextExtensions.UseTaxAppNpgsql`.

## Conventions

- snake_case naming, `ci_collation` for text, jsonb through `PropertyJsonNeverNull`.
- `ContextBase` forces Restrict foreign keys, so deletes are explicit and child-first inside one `SaveChanges` (see `RemoveReturnTrees` in Services.Core).
- Money columns are `Precision(12, 2)`.

## Known gaps and verification status

No migration exists yet; the schema has not been created in Postgres.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
