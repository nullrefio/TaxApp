# Mock W-2s for the demo users

Fictional W-2 PDFs for tax years **2025** and **2026**, one per employee per year (spouses get their own), for the
seeded demo accounts `demo2@example.com` … `demo12@example.com` (`demo1` is deliberately empty). Everything is made up:
names, employers, addresses, EINs, and SSNs (which start with 9, so they can never be a real person's). Every page is
stamped "MOCK DATA FOR TESTING".

| Folder / file | What it is |
|---|---|
| `2025/`, `2026/` | `<user>-<primary\|spouse>-<lastname>-W2-<year>.pdf`, 15 per year. Page 1 is Copy B (federal), page 2 is Copy 2 (state/local) |
| `manifest.json` | Ground truth for every PDF: employee, employer and every box value. Expected result for parser tests, and the W-2 amounts the seeder uses |
| `personas.json` | Who each demo user is: name, date of birth, SSN, address, profession, employer, filing status, dependents. Read by the seeder |
| `generate_w2s.py` | Regenerates all of the above (`pip install reportlab`, then `python generate_w2s.py`). Output is deterministic |

## The seeder uses these files

`MockDataSeeder` (in `src/Nullref.TaxApp.MockData`) embeds `personas.json` and `manifest.json` and builds each demo return from them for tax year
**2026**: the same names, SSNs, address, dependents, employer, and boxes 1 to 6 as the PDF a demo user would upload. Change the people in
`generate_w2s.py`, rerun it, then reseed the database. Do not edit the JSON by hand. The 2025 PDFs exist for upload testing only, because the app
has rules for 2026 alone.

## The people

| User | Filing status | Profession (2025 salary) | State |
|---|---|---|---|
| demo2 | Single | Registered Nurse ($88,000) | TX |
| demo3 | MFJ | Software Engineer ($142,000) + spouse Elementary School Teacher ($61,000) | CO |
| demo4 | Head of household | Warehouse Operations Supervisor ($58,000) | OH (Columbus city tax) |
| demo5 | Single | Marketing Manager ($96,000) | FL |
| demo6 | MFJ | Mechanical Engineer ($118,000) + spouse Dental Hygienist ($84,000) | OR |
| demo7 | Head of household | Restaurant General Manager ($64,000) | TX |
| demo8 | Single | Journeyman Electrician ($72,000) | CO |
| demo9 | MFJ | Staff Accountant ($87,000) + spouse Staff Pharmacist ($128,000) | OH (Columbus city tax) |
| demo10 | Head of household | Paramedic ($67,000) | OR |
| demo11 | Single | Sales Director ($195,000, above the Social Security wage base) | FL |
| demo12 | MFJ | Civil Engineer ($105,000) + spouse Graphic Designer ($68,000) | TX |

2026 salaries are the 2025 salary plus 3%, rounded to the nearest $100.

## How realistic the numbers are

- Box 1 = gross pay minus section 125 health premiums and 401(k) deferrals (code D).
- Boxes 3 and 5 exclude only the section 125 premiums. Box 3 is capped at the Social Security wage base
  ($176,100 for 2025, $184,500 for 2026).
- Boxes 4 and 6 are 6.2% and 1.45%. Box 12 uses D (401(k)) and DD (employer health cost). Neither is stored by the app, so a parser should drop them. Employer HSA (code W) is left out on purpose: the app stops on it. Box 13 retirement-plan is ticked when there is a 401(k).
- Boxes 15 to 17 (state), box 14 (CO FAMLI, OR statewide transit tax, OR paid leave) and boxes 18 to 20 (Columbus city tax) follow each state's
  rough rates. TX and FL have no state tax, so those boxes are blank.
- Box 2 is an approximate annualised federal withholding using the filing status's standard deduction and brackets. It is **not** the tax engine's
  output and will not match a computed refund. The 2026 thresholds should be double-checked before you rely on them.

## Getting a W-2 PDF into the system

Built: `W2PdfParser` in `src/Nullref.TaxApp.Forms/W2Import` reads these PDFs (its tests compare every one with `manifest.json`), `POST /api/v1/w2-import` exposes it, and 
the website's **Start from my W-2** button (Your returns page, `/import`) uploads a PDF, shows what was read, asks for a date of birth, and creates the return. 
The 2025 PDFs parse fine but the site refuses them, as it has rules for 2026 only. The notes below are the design it follows.

The PDFs have a real text layer, so no OCR is needed for these. A parser should:

1. Extract words with positions (PdfPig for .NET, or PDFsharp with a text extractor). Parse **page 1 only**: page 2 is a duplicate for state filing.
2. Anchor on each box label ("1  Wages, tips, other compensation", "12a", "15  State" and so on) and read the value inside that cell's rectangle,
   rather than relying on text order. Real payroll PDFs differ in layout, so anchoring on labels is what generalises.
3. Map the result to the existing W-2 write model (employer name and EIN, boxes 1 to 6, box 12 entries, statutory-employee flag) and show it to the user
   on the W-2 step as a pre-filled form to confirm. Never save parsed values silently.
4. Treat the file as untrusted input: size and page limits, PDF only, no storage of the file after parsing, and no logging of SSNs.
5. Test it against `manifest.json`: every PDF has an expected value for every box.

Scanned or photographed W-2s need OCR and are refused with a clear message. Not built: uploading a W-2 from inside an existing return's W-2 step, and OCR.
