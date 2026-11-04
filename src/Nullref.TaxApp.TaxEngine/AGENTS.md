# Nullref.TaxApp.TaxEngine

Pure calculation engine, no I/O: `ReturnCalculator.Calculate(ReturnInput, TaxYearRules) -> ReturnWorksheet`. Rules are data in `Rules/TaxYear2026.json` (status "draft"). Steps run in a fixed order: income, standard deduction, Schedule 1-A, charitable, taxable income, tax (Tax Table below $100,000), Schedule 8812, total tax, payments.

## Conventions

- Whole-dollar rounding is away from zero (`ReturnWorksheet.Round`).
- Unsupported situations throw `RuleNotSupportedException`; bad input throws `ReturnInputException`. The engine never guesses.
- Change a figure only in the rules JSON, with its source note.

## Known gaps and verification status

Verified in the cloud: 45 tests pass. The 2026 figures are still marked draft and need a second person's hand check.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
