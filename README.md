# TaxApp: a plain-language tax return for people who just have a W-2

TaxApp is a web app that walks someone through a simple U.S. federal income tax return for tax year 2025, one easy question at a time, and produces a filled-in Form 1040 packet to print, sign and mail.

It is built for people who do not know tax words, are on a phone, and should not have to guess what "adjusted gross income" means.

| Start | Check your W-2 | See the result | Print and mail |
|---|---|---|---|
| ![Home page](docs/images/home.png) | ![W-2 check screen that looks like the paper form](docs/images/w2-replica.png) | ![Refund review screen](docs/images/review.png) | ![Filled Form 1040, page 1](docs/images/form-1040.png) |

*All names and numbers in the screenshots are made up.*

> **Not tax advice.** This is a personal engineering project, not a certified or IRS-approved product. Check every number before you sign and mail anything.

## What it covers

It is deliberately **not** the whole tax code. It handles common returns built around W-2 wages, and stops early, in plain words, when a situation is outside that.

**Income:** W-2s (several jobs, both spouses), 1099-INT, 1099-DIV, SSA-1099, 1099-R (distribution codes 1, 2, 3, 4, 7, G, Q), 1099-G and simple 1099-B sales.

**Calculated:** standard deduction, the Schedule 1-A deductions (tips, overtime, seniors), charitable deduction, the Tax Table and the qualified dividends and capital gain worksheet, taxable Social Security, child tax credit, Earned Income Credit, Saver's Credit, dependent care and education credits, HSA, Additional Medicare Tax and excess Social Security.

**Printed:** Form 1040, Schedules 1, 1-A, 2, 3, 8812 and EIC, Forms 8880, 8889 and 8959, and a mailing instruction sheet.

**Calculated but not yet printable:** Schedule B, Schedule D, Form 2441, Form 8863, more than four dependents, and two-spouse family HSAs. The app says so on the review screen, before the user tries to print.

**Out of scope:** self-employment, rentals, crypto, itemized deductions, married filing separately, part-year residents, Marketplace health insurance, state returns and e-filing.

## How it works

```
Angular site  ──►  ASP.NET Core API  ──►  services (MediatR)  ──►  PostgreSQL (EF Core)
                                              │
                                              ├──►  TaxEngine   pure calculation, no I/O
                                              └──►  Forms       fills the official IRS PDFs
```

| Part | What it does |
|---|---|
| `TaxEngine` | `ReturnCalculator.Calculate(input, rules)` returns a worksheet. It runs small ordered steps, each filling a few lines from earlier ones. |
| `Rules/TaxYear2025.json` | Brackets, limits and thresholds are data with source notes, not constants in code. |
| `Forms` | Maps worksheet lines to the fields of the IRS PDFs (PDFsharp) and builds the mailing packet. |
| `WebsiteApi` and `Services.Core` | Accounts, returns, documents and ownership checks. |
| `Website` | Angular 22 standalone components and signals. |

The engine never guesses. An unsupported case raises an error that names the rule, and the app turns it into a plain-language stop.

## Design choices for real people

- **A few yes/no questions first**, before any account, so nobody types for ten minutes only to learn the app cannot help them.
- **A W-2 screen that looks like the paper W-2.** Users compare box by box instead of translating field names.
- **Upload, photo or typing.** Photo text recognition runs on the device.
- **Short words and one thing per screen.**
- **Privacy by default.** The Social Security number is not requested or stored until the print step. It and bank numbers are encrypted at rest.

## How it was built

I built it in phases, with conventions written down in the repository, using AI assistance (Claude) for much of the implementation and review. The interesting work was in keeping that honest:

- **A pure engine** that can be tested without a database or web server.
- **Table checks:** the engine is compared with the published IRS Tax Table and EIC Table row by row.
- **Golden returns:** complete worked examples that pin down whole-return results.
- **End-to-end walks** in a real browser at phone size, from the first question to the PDF. These found problems that unit tests had missed, such as a new user being unable to create a return on a real database.

At the last run, 324 .NET tests and 141 website tests passed.

### Known limits

- The 2025 figures were checked against the IRS forms and instructions, including a separate AI review ([notes](src/docs/verification-2025.md)). A second person has **not** yet checked them or the hand-worked golden returns.
- Password reset does not send email yet.
- Only tax year 2025 is offered.

## Running it

The `Nullref.*` packages restore from the public feed `https://nuget.nullref.io/index.json`, which `src/nuget.config` already lists. You need the .NET 10 SDK, Node.js and PostgreSQL:

```bash
cd src
dotnet test TaxApp.slnx
dotnet run --project Nullref.TaxApp.DataStorage.Migrations
dotnet run --project Nullref.TaxApp.WebsiteApi

cd Nullref.TaxApp.Website
npm ci
npm start
```

Connection strings and keys come from configuration. See the `AGENTS.md` files in `src` for setup notes.

## License

[MIT](LICENSE), copyright 2026 Christopher Davis. The IRS form templates are U.S. government works, and third-party libraries keep their own licenses.
