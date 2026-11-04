# Nullref.TaxApp.Forms

Builds the printable packet in memory with PDFsharp: `PacketBuilder` fills IRS AcroForm PDFs from `FormValues`, appends `MailingSheet`, and returns bytes. `FieldMap<year>.json` maps engine line ids and `HeaderKeys` to PDF field names; `WhereToFile<year>.json` holds processing-center addresses; templates are embedded from `Templates/<year>/`.

## Conventions

- A missing template, map entry or PDF field throws `FormTemplateException`; it must never print a blank.
- No IRS address or field name is invented: the shipped JSON is marked "unmapped" and "unpopulated".
- Field lookup walks hierarchical names (`topmostSubform[0].Page1[0].f1_1[0]`) and also accepts a flat partial name.

## Known gaps and verification status

8 tests pass in the cloud against a generated fixture form. The real 2026 PDFs are not installed.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
