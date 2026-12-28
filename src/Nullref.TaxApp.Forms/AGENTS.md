# Nullref.TaxApp.Forms

Builds the printable packet in memory with PDFsharp: `PacketBuilder` fills IRS AcroForm PDFs from `FormValues`, appends `MailingSheet`, and returns bytes. `FieldMap<year>.json` maps engine line ids and `HeaderKeys` to PDF field names; `WhereToFile<year>.json` holds processing-center addresses; templates are embedded from `Templates/<year>/`.

`W2Import/` reads a W-2 PDF (`W2PdfParser`, PdfPig): it finds each box's printed label and reads the text inside that box's cell, page 1 only, so it needs a text layer (no OCR). It returns `ParsedW2` for the person to confirm; nothing is stored or logged.

`PacketAssembler` combines the engine's printed lines (`TaxEngine/Printing/FormLineBuilder`) with names, SSNs, address and dependents. Each form is **flattened** onto its page (`PacketBuilder.Flatten`): importing pages drops the AcroForm and Chrome/Preview would show blanks, so the packet carries plain page content. XFA is stripped from the IRS templates. Order: 1040, Schedules 1, 2, 3, 1-A, EIC, 8812, Forms 8889, 8880, 8959, mailing sheet.

## Conventions

- A missing template, map entry or PDF field throws `FormTemplateException`; it must never print a blank.
- `FieldMap2025.json` was generated from the final 2025 IRS PDFs by line label and checked by rendering every form (generator: map by trailing line label, then manual header/checkbox entries). Redo that check each year.
- Check boxes are ticked through the widget's own on-state (`/1`, `/2`), which also covers radio groups.
- SSN fields are nine-character comb fields: digits only.
- The font comes from the OS (Arial on Windows; DejaVu/Liberation on Linux): the server needs a TrueType font installed.
- Field lookup walks hierarchical names (`topmostSubform[0].Page1[0].f1_1[0]`) and also accepts a flat partial name.

## Known gaps and verification status

Tests pass in the cloud, including end-to-end packets from the engine through the real 2025 PDFs read back from the finished file (`Packet2025Tests`). The 34 mock W-2 parser tests need the repo's `mock-returns/` folder and were not run in the cloud. Not printable yet (refused with a clear message): Schedule B (over $1,500), Schedule D, Form 2441, Form 8863, more than four dependents, two spouses with HSAs sharing family coverage. Not second-person checked.

See `../AGENTS.md` for the solution-wide layout, dependency order and gaps.
