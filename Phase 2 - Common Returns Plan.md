# TaxApp Phase 2: Common Returns Plan

Nov 4, 2026 · builds on `W-2 Tax Wizard Plan.md` (v1)

Phase 2 widens TaxApp from "W-2 wages only" to the documents most households actually receive: retirement and HSA entries on the W-2, bank interest, fund dividends, Social Security, pensions and IRA withdrawals, unemployment, plus the common credits (EITC, Saver's Credit, child care, education) and deductions (student loan interest, IRA, educator). It still stops at the door for self-employment, rentals, itemizing, the Premium Tax Credit and anything else that needs judgment rather than arithmetic.

Everything here follows `C:\code\standards\standards.md` and the v1 architecture: new figures go in the per-year rules file, new math goes in `TaxEngine` steps, new inputs go through feature slices in `DataStorage.Services.Core`, and the output is still a PDF the filer prints and mails. No e-file.

## Summary

- **401(k) is nearly free.** Employee deferrals are already left out of W-2 box 1, so a 401(k), 403(b), 457 or Roth 401(k) needs no new form: v1 only has to stop rejecting box 12 codes D, E, G, AA, BB and EE. The only places they matter are the Saver's Credit and the IRA deduction test.
- **HSA is mid-sized.** Anyone with an HSA, including one funded only through payroll (box 12 code W), must file Form 8889. With about 41.7 million HSA accounts at the end of 2025, that is one of the most common reasons a "simple" filer gets stopped.
- **The biggest coverage jump is income documents, not deductions.** About 31% of returns report taxable interest, 21% dividends, 19% pensions, 16% taxable Social Security and 10% IRA withdrawals. All are plain arithmetic from a form the filer already holds.
- **EITC is the most valuable single credit** for the target households (about 23.6 million returns) and the riskiest to get wrong. It gets its own wave and its own test suite.
- **Coverage estimate.** v1 plus these waves should reach roughly 55 to 65% of individual returns, which supports your "about half" target. The IRS does not publish how the excluded items overlap, so the honest bounds are 41% to 81%; see "How much of the population this reaches".

## Who this reaches

Number of returns showing each item, tax year 2022 (IRS SOI preliminary data, 160.7 million returns in total), except where marked 2023 (SOI line-item estimates, 160.6 million returns).

| Item | Returns | Share | Where it lands |
| --- | --- | --- | --- |
| Salaries and wages | 127.5M | 79% | v1 |
| Taxable interest (1099-INT) | 50.0M | 31% | Wave C |
| Ordinary dividends (1099-DIV) | 33.0M | 21% | Wave C |
| Taxable pensions and annuities (1099-R) | 30.4M | 19% | Wave C |
| Taxable Social Security benefits (SSA-1099) | 25.2M | 16% | Wave C |
| Earned Income Tax Credit | 23.6M | 15% | Wave D |
| Taxable IRA distributions (1099-R) | 16.6M | 10% | Wave C |
| Saver's Credit (Form 8880) | 10.4M (2023) | 6% | Wave D |
| Education credits (Form 8863) | 8.4M (2023) | 5% | Wave E |
| Child and dependent care credit (Form 2441) | 6.5M (2023) | 4% | Wave E |
| Student loan interest deduction | 6.8M (2023) | 4% | Wave D |
| Unemployment compensation (1099-G) | 4.7M | 3% | Wave C |
| Educator expenses | 3.8M (2023) | 2% | Wave A |
| IRA contribution deduction | 2.4M | 2% | Wave D |
| HSA deduction (personal contributions only) | 2.1M | 1% | Wave B |
| Excess Social Security tax withheld | 1.7M (2023) | 1% | Wave A |
| HSA accounts of any kind (each needs Form 8889) | 41.7M accounts, end of 2025 | n/a | Wave B |

**Still out of scope**

| Item | Returns | Why it stays out |
| --- | --- | --- |
| Self-employment (Schedule C) | 30.5M | Business expenses, self-employment tax, QBI: judgment, not arithmetic |
| Rental, royalty, partnership, S corp (Schedule E) | 20.2M (2023) | Depreciation, passive loss rules, K-1s |
| Net capital gain (Schedule D) | 16.9M | Partly reachable in the Wave F stretch: brokerage sales with basis reported and no adjustments |
| Itemized deductions (Schedule A) | 15.3M | SALT cap changes, mortgage rules; a phase 3 candidate |
| Premium Tax Credit (Form 8962) | 7.9M | From 2026 the repayment cap on excess advance credit is gone, so a wrong 8962 can cost a filer thousands; a phase 3 candidate |
| Married filing separately | 4.1M (2023) | A separate rule matrix for every credit; a phase 3 candidate |

## How much of the population this reaches

The excluded groups above add up to 94.7 million returns if nobody is in two of them, and at least 30.5 million (the largest one) if they all overlap. So after phase 2 the in-scope share is between 41% and 81% of returns, before the smaller gates (foreign accounts, kiddie tax, lump-sum Social Security and the like). Business owners, landlords, itemizers and investors overlap heavily, so the true figure sits well inside that range; 55 to 65% is a reasonable working estimate.

Two ways to firm it up:

- **Measure it.** Log every gate stop by `GateReasonConstants` value (no personal data) and report the stop rate per reason. After one filing season this gives the real overlap for TaxApp's own users.
- **Benchmark it.** The IRS VITA program's Scope of Service chart (in Publication 4012) defines the "basic" return that volunteers prepare. Phase 2 lands very close to VITA basic scope plus HSA, which VITA treats as a separate certification.

## The waves

Each wave ships on its own: rules data, engine steps, entities, API, wizard screens and golden returns together. Ordered by reach for the effort.

| Wave | Adds | New forms and worksheets | Effort |
| --- | --- | --- | --- |
| A. W-2 details and filing basics | All common box 12 codes (401(k) and friends), several W-2s per person, excess Social Security, Additional Medicare Tax, dependent filers, qualifying surviving spouse, educator expenses, estimated payments | Schedule 1 Part II, Schedule 2, Schedule 3, Form 8959 | 1.5 weeks |
| B. Health savings accounts | Payroll and personal HSA contributions, HSA distributions | Form 8889 | 1.5 weeks |
| C. Income documents | 1099-INT, 1099-DIV, SSA-1099, 1099-R, 1099-G | Schedule B, Social Security Benefits Worksheet, Qualified Dividends and Capital Gain Tax Worksheet, Form 8995 (REIT dividends only), foreign tax credit without Form 1116 | 3 weeks |
| D. Low-income and saver credits, adjustments | EITC, Saver's Credit, student loan interest, traditional IRA deduction | Schedule EIC, Form 8880, IRA and student loan worksheets | 3 weeks |
| E. Family credits | Child and dependent care credit, education credits | Form 2441, Form 8863 | 2.5 weeks |
| F. Stretch: simple brokerage sales | 1099-B sales with basis reported to the IRS and no adjustments | Schedule D (no Form 8949) | 2 weeks |

## Wave A: W-2 details and filing basics

Small changes that remove the most common v1 stop screens.

**W-2 box 12 allow-list.** The allowed codes become rules data, so a code can move from "stop" to "allowed" without an engine change.

| Codes | Meaning | Handling |
| --- | --- | --- |
| D, E, F, G, S, AA, BB, EE | 401(k), 403(b), SEP, 457(b), SIMPLE, and Roth versions | Allowed. Already excluded from or included in box 1 as required; summed per person for the Saver's Credit (Wave D) |
| C, DD, J, P, V, Y | Group-term life over $50,000, employer health cost, nontaxable sick pay, moving reimbursement, stock option income, 409A deferrals | Allowed, informational only |
| W | HSA employer and payroll contributions | Allowed from Wave B; stop until then |
| TP, TT, TA | Qualified tips, overtime, Trump account | Already handled in v1 (TA informational) |
| A, B, M, N, H, K, L, Q, R, T, Z, FF, GG, HH, II | Uncollected taxes, golden parachute, combat pay, Archer MSA, adoption, 409A income, QSEHRA, 83(i) and others | Still stop, each with its own reason |

**Box 13 "Retirement plan" checkbox** is captured on every W-2. Wave D needs it to decide whether an IRA contribution is deductible.

**Several W-2s per person.** Drop the one-W-2-per-filer rule. When one person's Social Security tax across employers (box 4) exceeds 6.2% of the 2026 wage base, the excess goes on Schedule 3 as a refundable credit. The wage base lives in the rules file. One employer over-withholding is the employer's error to fix, not a credit, so that case shows a message instead.

**Additional Medicare Tax (Form 8959).** v1 never checked this: wages over $200,000 ($250,000 joint) owe 0.9% extra, and employers withhold it only above $200,000 per job. Wave A computes Form 8959 Parts I and V and carries the result to Schedule 2 and the withholding credit to line 25c. This closes a correctness gap in v1, not just a coverage gap.

**Dependent filers.** A teenager or student whom someone else can claim gets the dependent standard deduction: the larger of $1,350 or earned income plus $450, capped at the regular amount. Such filers can't take the EITC or Saver's Credit. Investment income over $2,700 (twice the $1,350 kiddie-tax threshold) means Form 8615, which still stops.

**Qualifying surviving spouse** uses the joint tax table and standard deduction; the wizard asks for the spouse's year of death and a dependent child in the home.

**Educator expenses.** Up to $350 per eligible K-12 educator in 2026 ($700 if both spouses qualify), on Schedule 1 Part II.

**Estimated payments and prior-year overpayment** go on line 26. The app does not compute the underpayment penalty (Form 2210); the instructions let the IRS figure it and send a bill, and the print step says so.

**Refund delivery.** The IRS began phasing out paper refund checks for individuals on Sept. 30, 2025. The print step makes direct deposit the default and explains why, instead of treating it as optional.

## Wave B: Health savings accounts

Form 8889, one per spouse who has an HSA. 2026 limits: $4,400 self-only, $8,750 family, plus $1,000 for an account holder 55 or older.

- **Coverage by month.** The filer marks each month as self-only, family or none; the limit is the average of the monthly limits. Months enrolled in Medicare count as none.
- **Contributions.** Employer and payroll contributions come from W-2 box 12 code W. Personal contributions made outside payroll (Form 5498-SA, or the filer's own records for contributions made by April 15, 2027) become the HSA deduction on Schedule 1. The wizard says plainly that code W money is already untaxed and must not be entered again; this is the most common HSA mistake.
- **Distributions.** Form 1099-SA box 1 minus qualified medical expenses paid from the HSA. Any excess is taxable on Schedule 1, plus a 20% additional tax on Schedule 2 unless the holder was 65 or older or disabled.
- **Joint family coverage.** When both spouses have family coverage, the family limit is shared; the wizard asks how to split it, defaulting to half each.
- **Still stops:** contributions over the limit (Form 5329); the last-month rule and its testing period; Archer and Medicare Advantage MSAs; an IRA-to-HSA funding distribution; 1099-SA codes other than normal distributions.
- **2026 law note.** From 2026, bronze and catastrophic marketplace plans and direct primary care arrangements no longer block HSA eligibility. This only changes the eligibility help text, not the math.

## Wave C: Income documents

The largest coverage gain in the plan. Each document is entered as a card laid out like the paper form, with the IRS box numbers as labels.

**1099-INT.** Box 1 and box 3 (U.S. savings bond and Treasury interest) to line 2b; box 8 tax-exempt interest to line 2a; box 2 early withdrawal penalty to Schedule 1; box 4 withholding to line 25b. Schedule B Part I when taxable interest exceeds $1,500. Stops on: box 9 private activity bond interest, box 10 market discount, savings bond interest used for education (Form 8815).

**1099-DIV.** Box 1a ordinary and 1b qualified dividends to line 3; box 2a capital gain distributions straight to line 7 with the "no Schedule D required" box, allowed when there are no other gains; box 4 withholding. Stops on: boxes 2b to 2f (unrecaptured section 1250, section 1202, collectibles, 897 gains), box 13 private activity bond dividends.

- **Preferential rates.** When qualified dividends or capital gain distributions are present, the tax step uses the Qualified Dividends and Capital Gain Tax Worksheet with the 2026 0%, 15% and 20% thresholds from Rev. Proc. 2025-32, instead of the plain Tax Table.
- **REIT dividends (box 5).** Common in index funds. They earn a 20% deduction on Form 8995, limited by taxable income; above the Form 8995 income threshold (Rev. Proc. 2025-32) the app stops for Form 8995-A.
- **Foreign tax (box 7).** Also common in index funds. Taken as a credit on Schedule 3 without Form 1116 when total foreign tax is $300 or less ($600 joint), all of it is on 1099s, and the filer confirms the holding period; otherwise stop.
- **Net Investment Income Tax.** Above $200,000 MAGI ($250,000 joint) with investment income, Form 8960 applies; stop.

**Schedule B Part III.** Any return that needs Schedule B must answer the foreign account and foreign trust questions. A "yes" stops the return, because it brings FBAR filing with it.

**SSA-1099.** Box 5 net benefits to line 6a; the Social Security Benefits Worksheet gives the taxable part for line 6b (base amounts $25,000, or $32,000 joint, fixed by law); box 6 withholding to line 25b. Stops on: a lump-sum payment covering earlier years (Publication 915 election), RRB-1099-R railroad benefits.

**1099-R** (pensions, annuities, IRAs, 401(k) withdrawals). Box 1 gross to line 4a or 5a depending on the IRA box; box 2a taxable to 4b or 5b; box 4 withholding to line 25b.

| Box 7 code | Meaning | Handling |
| --- | --- | --- |
| 7 | Normal distribution | Taxable as shown in box 2a |
| G | Direct rollover | Not taxable; line 4b or 5b shows zero and "Rollover" |
| 1 | Early distribution, no known exception | Taxable, plus 10% on Schedule 2 entered directly, without Form 5329, when the filer claims no exception |
| 2, 3, 4 | Early with exception, disability, death | Taxable, no additional tax |
| Q | Qualified Roth distribution | Not taxable |
| Anything else | | Stop |

1099-R also stops when box 2b "taxable amount not determined" is checked (needs the Simplified Method), when the filer has ever made nondeductible IRA contributions (Form 8606), and for qualified charitable distributions.

**1099-G.** Box 1 unemployment to Schedule 1; box 4 withholding. Box 2 state or local refund is not taxable for anyone who took the standard deduction on their 2025 return; the wizard asks, and a "yes, I itemized" stops. Box 3 for a year other than 2025, and boxes 5 to 9, stop.

## Wave D: Low-income and saver credits, adjustments

**Earned Income Tax Credit (Schedule EIC).** 2026 figures from Rev. Proc. 2025-32 §4.06:

| Qualifying children | Earned income amount | Maximum credit | Phase-out starts (joint / other) | Credit ends (joint / other) |
| --- | --- | --- | --- | --- |
| 0 | $8,680 | $664 | $18,140 / $10,860 | $26,820 / $19,540 |
| 1 | $13,020 | $4,427 | $31,160 / $23,890 | $58,863 / $51,593 |
| 2 | $18,290 | $7,316 | $31,160 / $23,890 | $65,899 / $58,629 |
| 3 or more | $18,290 | $8,231 | $31,160 / $23,890 | $70,244 / $62,974 |

- Investment income limit $12,200. No credit for dependent filers, or for filers without children outside ages 25 to 64.
- Qualifying child tests: relationship, age (under 19, under 24 and a full-time student, or permanently disabled), lived with the filer in the U.S. more than half the year, and an SSN valid for work.
- The engine generates the IRS EIC Table from the formula and checks it row by row against the published table, as it does for the Tax Table.
- **Stops:** a child who could also be claimed by someone else living with them (tie-breaker rules), nontaxable combat pay (box 12 code Q), Medicaid waiver payments (code II), the separated-spouse rule, a prior-year EITC ban.
- **Refund timing.** By law the IRS holds refunds that include the EITC or Additional Child Tax Credit until mid-February; the print step says so.

**Saver's Credit (Form 8880).** Contributions are W-2 elective deferrals (box 12 codes D, E, F, G, H, S, AA, BB, EE) plus traditional and Roth IRA contributions, minus distributions in the testing period, up to $2,000 per person. 2026 AGI limits: $80,500 joint, $60,375 head of household, $40,250 single (IR-2025-111); the 50%, 20% and 10% rate tiers come from the Form 8880 instructions. No credit for anyone under 18, a full-time student or a dependent. Tax year 2026 is the last year for this credit: from 2027 it becomes the Saver's Match, which works differently and will need its own plan.

**Student loan interest (Form 1098-E).** Up to $2,500 on Schedule 1, phased out between $85,000 and $100,000 MAGI ($175,000 to $205,000 joint) in 2026. Not allowed for dependent filers.

**Traditional IRA deduction.** 2026 limit $7,500, plus $1,100 at 50 or older, capped at compensation, with spousal IRAs allowed. When a filer or spouse has the W-2 box 13 retirement plan box checked, the deduction phases out over 2026 ranges from IR-2025-111: $81,000 to $91,000 single; $129,000 to $149,000 joint when the contributor is covered; $242,000 to $252,000 joint when only the spouse is covered. **Stops:** any part that turns out nondeductible (Form 8606), and Roth contributions above the Roth phase-out start (excess contribution, Form 5329).

## Wave E: Family credits

Each is a larger form with more questions, but both are common in exactly the families phase 2 targets.

**Child and dependent care credit (Form 2441).** The 2025 law raised the credit for 2026: 50% of expenses at the lowest incomes, stepping down to 35% and then to 20% at higher incomes, on up to $3,000 of expenses for one qualifying person or $6,000 for two or more. The step-down thresholds go in the rules file from the final 2026 Form 2441 instructions. Employer dependent care benefits in W-2 box 10 (no longer a stop) go through Form 2441 Part III; the 2026 exclusion limit is confirmed from the same instructions. Each care provider needs a name, address and TIN; a provider's SSN is encrypted like any other. **Stops:** a student or disabled spouse treated as having earned income, care paid to the filer's own child under 19 or a dependent.

**Education credits (Form 8863, Form 1098-T).** American Opportunity Credit up to $2,500 per student, 40% refundable; Lifetime Learning Credit 20% of up to $10,000 per return; both phase out between $80,000 and $90,000 MAGI ($160,000 to $180,000 joint), amounts fixed by law. The wizard asks the American Opportunity eligibility questions: first four years of college, at least half-time, credit not already claimed four times, no felony drug conviction. Confirm any new SSN requirement for the American Opportunity Credit in the final 2026 Form 8863 instructions. **Stops:** scholarships larger than qualified expenses (taxable scholarship income), a student who is someone else's dependent claiming the credit themselves.

**Credit ordering.** With these, several nonrefundable credits compete for the same tax. The engine applies them in the order the 2026 forms prescribe: foreign tax credit, child care, education, Saver's Credit, then the Child Tax Credit through its Credit Limit Worksheet, then the refundable credits. One test per pair of credits checks that the order matches the worksheets.

## Wave F (stretch): simple brokerage sales

Many fund investors sell a little each year. When every sale on a 1099-B has basis reported to the IRS (box 12 checked) and no adjustments (no wash sales in box 1g), the totals go straight to Schedule D lines 1a and 8a, with no Form 8949. A 2025 capital loss carryover is entered from last year's Schedule D. Losses are limited to $3,000 a year.

**Stops:** noncovered securities, wash sales, employee stock plans (basis is often wrong on the 1099-B), collectibles, inherited shares without reported basis, section 1250 gains, Net Investment Income Tax.

This is the step from "simple" toward "investor", so ship it only after A to E have a season of real use.

## Engine changes

- **New steps,** in this order: income from documents; Schedule B; Social Security taxable part; adjustments (educator, HSA, student loan, IRA, early withdrawal penalty); standard deduction (with the dependent-filer rule); Schedule 1-A; charitable deduction; Form 8995; taxable income; tax (Tax Table, or the Qualified Dividends and Capital Gain Tax Worksheet); nonrefundable credits in the prescribed order; Schedule 2 additional taxes (Form 8959, 10% early distribution, 20% HSA); refundable credits (EITC, Additional Child Tax Credit, American Opportunity, excess Social Security); payments; result.
- **Worksheets are steps too.** Each IRS worksheet (Social Security Benefits, Qualified Dividends and Capital Gain, Student Loan Interest, IRA Deduction, EIC Worksheet A, Credit Limit Worksheet) writes its own numbered lines with stable ids such as `WS.SSB.L18`. The review screen shows them like any form line, so "how was this computed" always ends at a printed IRS line.
- **New rules data** in `TaxYear2026.json`: Social Security wage base, Additional Medicare Tax thresholds, HSA limits, IRA limits and phase-outs, Saver's Credit tiers, EITC table, student loan phase-outs, educator limit, capital gain rate thresholds, Form 8995 threshold, child care rate steps, foreign tax direct-credit limits, the box 12 and 1099-R code tables. Each figure keeps its `source`.

## Data layer changes

One new migration on top of v1's `InitialCreate`. Entities follow §3 and §4 exactly as in v1.

| Change | Entity | Detail |
| --- | --- | --- |
| New | `TaxDocument` | `TaxReturnId`, `FilerId`, `Kind` (`TaxDocumentKindConstants`: 1099-INT, 1099-DIV, SSA-1099, 1099-R, 1099-G, 1099-SA, 1098-E, 1098-T, 1099-B summary), `PayerName`, `Payload` (jsonb, polymorphic through `[JsonPolymorphic]` per §9) |
| New | `HsaAccount` | `FilerId`, `MonthlyCoverage` (jsonb: 12 values), `PersonalContributions`, `QualifiedExpensesPaid`, `FamilyLimitShare` |
| New | `RetirementSaving` | `FilerId`, `TraditionalIraContribution`, `RothIraContribution`, `TestingPeriodDistributions` |
| New | `EstimatedPayment` | `TaxReturnId`, `PaymentDate` (`LocalDate` on models), `Amount` |
| New | `CareProvider` | `TaxReturnId`, name, address, `TinEncrypted`, `TinLast4`, `AmountPaid`, `QualifyingDependentIds` |
| Changed | `W2` | Drop the unique `FilerId` index (several W-2s per person); add `IsRetirementPlan` (box 13), box 11 |
| Changed | `Filer` | `CanBeClaimedAsDependent`, `IsFullTimeStudent`, `IsEligibleEducator`, `EducatorExpenses` |
| Changed | `Dependent` | `IsFullTimeStudent`, `IsPermanentlyDisabled`, `CareExpensesPaid`, `CouldBeClaimedByOther` |
| Changed | `TaxReturn` | `ItemizedPriorYear`, `PriorYearOverpaymentApplied`, `HasForeignAccount`, `SpouseYearOfDeath` |

One polymorphic `TaxDocument` table keeps the API and the wizard to one "document" resource instead of nine near-identical ones. Payloads hold no SSNs; the only new sensitive field is the care provider's TIN, encrypted with `SecretProtector` like the v1 SSNs.

## Service and API changes

| Feature | Service methods | Routes |
| --- | --- | --- |
| TaxDocument | `Get`, `Find`, `Create`, `Update`, `Delete`, polymorphic `ITaxDocumentModel` with one subtype per form, each listed with `[SwaggerSubType]` and `[JsonDerivedType]` | `GET`, `POST …/document`; `GET`, `PUT`, `DELETE …/document/{documentId}` |
| Hsa | `Find`, `Update` | `GET`, `PUT …/filer/{filerId}/hsa` |
| RetirementSaving | `Find`, `Update` | `GET`, `PUT …/filer/{filerId}/retirement-saving` |
| EstimatedPayment | `Create`, `Update`, `Delete` | `POST …/estimated-payment`; `PUT`, `DELETE …/estimated-payment/{estimatedPaymentId}` |
| CareProvider | `Create`, `Update`, `Delete` | `POST …/care-provider`; `PUT`, `DELETE …/care-provider/{careProviderId}` |
| Eligibility | `Update` gains the new questions | unchanged route |

Ownership, validation, single `SaveChangesAsync`, permission attributes and the stale-calculation rule all work exactly as in v1. A subtype added to `ITaxDocumentModel` lands with its `[SwaggerSubType]`, `[JsonDerivedType]` and mapper case in the same commit (§9).

## Website changes

- **The fit check becomes a checklist of what the filer received.** Items now supported route into the wizard instead of stopping it; only the still-excluded items show the stop screen.
- **Wizard steps:** Fit, Household, Filing status, Income (W-2s, then "What else did you receive?" with one card per document type), Health and retirement (HSA, IRA contributions), Credits and deductions (child care, education, student loan, educator, charity, estimated payments), Review, Print. The step guard skips any step with nothing to ask.
- **Document cards** copy the layout and box numbers of each IRS form, as the W-2 card does in v1, with a short help line on the boxes people misread (HSA code W, 1099-R box 7, 1099-DIV box 2a).
- **Review** groups lines by form and schedule, including the new worksheets.
- **Print** makes direct deposit the default, and adds the EITC refund-timing note when it applies.

## Rules data and IRS source documents

Added to `docs/irs-sources/2026/manifest.json` and transcribed into the rules file with a `source` per figure:

| Document | Used for |
| --- | --- |
| Schedules 1, 2, 3 and B, with the Form 1040 instructions | New lines; Schedule B Part III questions |
| Form 8959 and instructions | Additional Medicare Tax |
| Form 8889 and instructions; Publication 969 | HSA |
| Publication 915 | Social Security Benefits Worksheet |
| Publications 575 and 590-B; instructions for Forms 1099-R | Pensions and IRA distributions, box 7 codes |
| Instructions for Forms 1099-INT, 1099-DIV, 1099-G, 1099-SA, 1098-E, 1098-T | What each box means; the allow and stop lists |
| Form 8995 and instructions | REIT dividend deduction |
| Schedule EIC; Publication 596; the EIC Table in the 1040 instructions | EITC |
| Form 8880 and instructions; Notice 2025-67 | Saver's Credit tiers and limits |
| Publication 590-A | IRA deduction worksheet |
| Form 2441 and instructions | Child care credit, 2026 rate steps, box 10 exclusion |
| Form 8863 and instructions; Publication 970 | Education credits |
| Schedule D and instructions (Wave F) | Simple brokerage sales |
| Publication 4012 (VITA Volunteer Resource Guide) | Scope chart used as the benchmark for "simple" |

## Testing

The v1 approach scales: hand-worked golden returns reviewed by a second person, never values copied from the engine.

- **Golden returns grow from 40 to about 120,** at least 10 per wave, built around real household shapes: a retiree with Social Security, a pension and bank interest; a family with EITC, the Child Tax Credit and child care; a student dependent with a summer W-2; an HSA family with payroll and personal contributions and a distribution; a two-job couple with excess Social Security; a high earner hitting Additional Medicare Tax.
- **VITA material as a second source.** The IRS VITA training and certification publications include fully worked practice returns at basic and advanced levels. Re-work a selection with 2026 figures as additional golden returns; they come with IRS-approved answers.
- **Table tests.** The generated EIC Table equals the published one row by row, like the Tax Table.
- **Credit-ordering tests,** one per pair of nonrefundable credits.
- **Gate tests.** Every remaining stop reason has a test that it stops, and every item that moved from "stop" to "allowed" has a test that it no longer does.
- **Polymorphic API tests.** Each `ITaxDocumentModel` subtype round-trips through `POST` and `GET`, and `ApiSpecTest` keeps the swagger contract and the generated Angular client current.

## Build order, effort and release timing

| Wave | Effort | Depends on |
| --- | --- | --- |
| A. W-2 details and filing basics | 1.5 weeks | v1 |
| B. Health savings accounts | 1.5 weeks | A (Schedule 1 Part II, Schedule 2) |
| C. Income documents | 3 weeks | A |
| D. EITC, Saver's Credit, student loan, IRA | 3 weeks | A, C (investment income for the EITC) |
| E. Child care and education credits | 2.5 weeks | D (credit ordering) |
| F. Stretch: simple brokerage sales | 2 weeks | C (capital gain worksheet) |

Waves A to E total about 11.5 weeks for one engineer, including website screens and golden returns, plus one week of verification against the final forms each season. F adds 2 weeks.

**Timing.** v1 ships for the tax year 2026 season (January 2027). Wave A is small and fixes a v1 correctness gap (Additional Medicare Tax), so it is worth shipping during that season. Waves B to E are built through 2027 against tax year 2026 rules, which makes them testable with real forms, then switch to the tax year 2027 rules file when the IRS publishes the next Rev. Proc. in October 2027, for the January 2028 season. Two things change for 2027 and need checking then: the Saver's Credit becomes the Saver's Match, and the tips, overtime and senior deductions continue only through 2028.

## Risks and open questions

| Risk | Mitigation |
| --- | --- |
| EITC errors: the IRS audits EITC claims heavily, and a wrong qualifying-child answer costs the filer the credit and possibly a ban | Stop on every tie-breaker case; plain-language residency and relationship questions; the largest share of golden returns |
| HSA double counting: filers enter payroll contributions (code W) again as personal ones | Explicit help on the screen; a warning when personal contributions equal code W |
| Many 1099 variants (corrected forms, consolidated brokerage statements spanning several forms) | Entry by box; a consolidated statement is entered as its separate 1099-INT, 1099-DIV and 1099-B parts, with a help line saying so |
| The 2026 Form 2441, 8863 and 8880 details are not final yet | All rates and tiers in rules data, confirmed when the final instructions post |
| Premium Tax Credit stays out, and it affects millions | The fit check catches Form 1095-A; refer to Free File; phase 3 candidate |
| Coverage estimate is a range, not a measurement | Log gate stops by reason from day one |

**Open questions**

- [ ] Ship Wave A mid-season in 2027, or hold everything for the 2028 season?
- [ ] Include Wave F (brokerage sales), or keep phase 2 to "no Schedule D"?
- [ ] Offer Form 1040-SR for filers 65 and older? Same lines, larger type; it only changes the PDF.
- [ ] Add photo or PDF upload of tax documents with field extraction, or keep manual entry by box?
- [ ] Which phase 3 candidate first: Premium Tax Credit, itemized deductions, or married filing separately?

## Sources

- [IRS SOI, Individual Income Tax Returns, Preliminary Data, Tax Year 2022](https://www.irs.gov/pub/irs-soi/soi-a-inpre-id2401.pdf)
- [IRS SOI, Individual Income Tax Returns Line Item Estimates, 2023 (Publication 4801)](https://www.irs.gov/pub/irs-access/p4801_accessible.pdf)
- [Rev. Proc. 2025-32, 2026 inflation adjustments](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf)
- [IR-2025-111: 401(k) limit increases to $24,500 for 2026, IRA limit to $7,500](https://www.irs.gov/newsroom/401k-limit-increases-to-24500-for-2026-ira-limit-increases-to-7500)
- [2026 HSA limits, Rev. Proc. 2025-19 (Journal of Accountancy)](https://www.journalofaccountancy.com/news/2025/may/hsa-inflation-adjusted-maximum-contribution-amounts-for-2026-announced/)
- [HSA assets top $174B in 2025 (InvestmentNews, Devenir data)](https://www.investmentnews.com/retirement-planning/hsa-assets-top-174-billion-in-2025-as-investment-accounts-surge/266328)
- [IRS to phase out paper tax refund checks](https://www.irs.gov/newsroom/irs-to-phase-out-paper-tax-refund-checks-starting-with-individual-taxpayers)
- [IRS updates premium tax credit for 2026 (NATP)](https://www.natptax.com/news-insights/blog/irs-updates-premium-tax-credit-for-2026/)
- [Dependent care credit rate rises to 50% (Instead)](https://instead.com/resources/blog/dependent-care-credit-rate-rises-to-50-percent)
