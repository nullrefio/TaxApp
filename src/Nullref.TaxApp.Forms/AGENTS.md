# Nullref.TaxApp.Forms

Builds the printable packet in memory with PDFsharp: `PacketBuilder` fills IRS AcroForm PDFs from `FormValues`, appends `MailingSheet`, and returns bytes. `FieldMap<year>.json` maps engine line ids and `HeaderKeys` to PDF field names; `WhereToFile<year>.json` holds processing-center addresses; templates are embedded from `Templates/<year>/`.

`W2Import/` reads a W-2 PDF (`W2PdfParser`, PdfPig): it finds each box's printed label and reads the text inside that box's cell, page 1 only, so it needs a text layer (no OCR). It returns `ParsedW2` for the person to confirm; nothing is stored or logged.

## Conventions

- A missing template, map entry or PDF field throws `FormTemplateException`; it must never print a blank.
- No IRS address or field name is invented: the shipped JSON is marked "unmapped" and "unpopulated".
- Field lookup walks hierarchical names (`topmostSubform[0].Page1[0].f1_1[0]`) and also accepts a flat partial name.

## Known gaps and verification status

8 tests pass in the cloud against a generated fixture form. 34 more parse every mock W-2 in `mock-returns/` and compare with `manifest.json`. The parser is only proven on that layout: real payroll PDFs vary, so the website always shows the result to be confirmed. The real 2026 PDFs are not installed.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
