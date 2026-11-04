# Nullref.TaxApp.TaxEngine

Pure calculation engine, no I/O: `ReturnCalculator.Calculate(ReturnInput, TaxYearRules) -> ReturnWorksheet`. Rules are data in `Rules/TaxYear2026.json` (status "draft"). Steps run in a fixed order: income, standard deduction, Schedule 1-A, charitable, taxable income, tax (Tax Table below $100,000), Schedule 8812, Additional Medicare Tax (Form 8959), total tax, excess Social Security (Schedule 3), payments.

## Conventions

- Whole-dollar rounding is away from zero (`ReturnWorksheet.Round`).
- Unsupported situations throw `RuleNotSupportedException`; bad input throws `ReturnInputException`. The engine never guesses.
- Change a figure only in the rules JSON, with its source note.

## Known gaps and verification status

Verified in the cloud: 116 tests pass (Wave C engine: 1099-INT/DIV/R/G and SSA-1099 inputs in `IncomeDocumentsInput`; Social Security Benefits Worksheet and Qualified Dividends and Capital Gain Tax Worksheet as `WS.SSB.L*` and `WS.QDCG.L*` lines; stops for REIT dividends, foreign tax, foreign accounts, NIIT, dependent investment income) (Phase 2 Wave A engine: dependent standard deduction, educator expenses, estimated payments, and Form 8959, excess Social Security, box 12 allow-list as rules data `box12.allowedCodes`, several W-2s per person). Printing Form 8959 and Schedule 3 needs templates and field maps, which are not added yet. The 2026 figures are still marked draft and need a second person's hand check.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.

## Phase 2 steps (waves A-F)

Pipeline order is in `ReturnCalculator`; credits run care, education, Saver's, then the child tax credit, and the Earned Income Credit is a payment. New inputs are `HsaInput`, `RetirementSavingInput`, `EducationInput`, `IncomeDocumentsInput` (including `SaleInput`) and the capital loss carryovers on `ReturnInput`. Worksheets: Social Security benefits (`WS.SSB`), Qualified Dividends and Capital Gain Tax (`WS.QDCG`), Schedule D (`ScheduleDWorksheet`). Unsupported cases throw `RuleNotSupportedException`. Tests: `WaveDTests`, `WaveETests`, `WaveFTests` and golden returns G1-G25 (hand-worked, not yet checked by a second person).
