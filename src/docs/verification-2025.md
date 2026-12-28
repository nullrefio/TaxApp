# Independent check of the 2025 figures (2026-11-05)

A separate reviewer (a different agent that had not seen the work) compared `TaxYear2025.json` with IRS sources and read the engine. It edited nothing. This is not a human second-person check: a person who knows tax still has to do that.

## Figures that match the IRS

Standard deductions (15,750 / 31,500 / 23,625), age 65 and blind add-ons (2,000 / 1,600), dependent standard deduction, all 2025 brackets, child tax credit amounts and phase-outs, tips and overtime caps and phase-out starts, senior deduction amount and phase-out start, Social Security wage base and rates, EIC earned income and phase-out amounts and the investment income limit, capital gain breakpoints, student loan interest phase-out, IRA limits and phase-outs, Roth phase-outs, Saver's credit 10% tier, educator expenses, kiddie tax threshold, education credit phase-outs. The maximum EIC amounts reproduce from the file.

## Not verified by the reviewer (still needs a person)

Child tax credit phase-out step, tips and overtime phase-out step ($100 per $1,000), senior phase-out rate (6%), Additional Medicare Tax thresholds, EIC phase-out and credit rates, Saver's credit 50% and 20% tiers, HSA contribution limits, dependent care table, education credit rates, Social Security benefit base amounts, NIIT thresholds, Schedule B $1,500, the $2,000 Saver's credit contribution limit, and the Box 12 allow-list.

## Logic concerns raised, and what we found

1. Tips and overtime phase-out order. The reviewer thought the reduction should apply to the cap first. The Schedule 1-A form (fetched 2026-11-05) takes the smaller of tips and $25,000 on line 7, then subtracts the phase-out reduction on line 12 to get line 13. Overtime has the same shape. The engine does the same. No change.
2. Senior deduction phase-out. The form computes the reduction once and takes it from $6,000 (line 35), then each eligible person gets that amount (lines 36a and 36b). The engine's 10,800 for a joint return with two seniors matches. No change.
3. Car loan interest. There is no deduction in the rules, but the fit check already stops anyone who has it (the "new car or truck loan" question). No change.
4. Qualifying surviving spouse standard deduction add-on. Confirmed as a bug: IRC 63(f)(3) gives the higher unmarried amount only to someone who is neither married nor a surviving spouse, so a surviving spouse gets the married amount (1,600 for 2025). Fixed in `StandardDeductionStep.cs`; an old test that expected the unmarried amount was wrong and was changed; a 2025 test was added. 186 engine tests pass.
5. Tips and overtime come from made-up Box 12 TP/TT codes and the occupation code is not checked. Known gap, unchanged.
6. Smaller items not checked line by line: payroll tax in Part II-B, the ACTC clamp for other dependents.

## Caveat

The form reading in items 1 and 2 came from a fetched summary of the Schedule 1-A text, not from a human reading the form. Check it again by hand.

## Sources

- IRS Schedule 1-A (Form 1040) PDF, https://www.irs.gov/pub/irs-pdf/f1040s1a.pdf
- IRS Form 1040 instructions, https://www.irs.gov/instructions/i1040gi
- Rev. Proc. 2024-40, https://www.irs.gov/pub/irs-drop/rp-24-40.pdf
- IRS One Big Beautiful Bill Act deductions page, https://www.irs.gov/newsroom/one-big-beautiful-bill-act-tax-deductions-for-working-americans-and-seniors
- SSA contribution and benefit base, https://www.ssa.gov/oact/cola/cbb.html
