using System.Globalization;
using System.Text.RegularExpressions;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.Annotations;
using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.IO;

namespace Nullref.TaxApp.Forms;

/// <summary>
/// Builds the printable packet in memory: the filled IRS forms in attachment order, then the mailing sheet. Nothing is
/// stored. A mapped field that is missing from the PDF throws, so a renamed field fails loudly instead of printing blank.
/// </summary>
public sealed class PacketBuilder
{
    private static readonly TaxFormConstants[] AttachmentOrder =
    [
        TaxFormConstants.Form1040,
        TaxFormConstants.Schedule1,
        TaxFormConstants.Schedule2,
        TaxFormConstants.Schedule3,
        TaxFormConstants.Schedule1A,
        TaxFormConstants.ScheduleEic,
        TaxFormConstants.Schedule8812,
        TaxFormConstants.Form8889,
        TaxFormConstants.Form8880,
        TaxFormConstants.Form8959,
    ];

    private readonly IFormTemplateProvider _templates;
    private readonly WhereToFile _whereToFile;

    public PacketBuilder(IFormTemplateProvider templates, WhereToFile whereToFile)
    {
        _templates = templates;
        _whereToFile = whereToFile;
    }

    public byte[] Build(PacketData data, FieldMap map)
    {
        FontSetup.Ensure();

        using var output = new PdfDocument();
        var filled = new List<PdfDocument>();

        try
        {
            var unknown = data.Forms.Select(f => f.Form).Distinct().Where(f => !AttachmentOrder.Contains(f)).ToList();
            if (unknown.Count > 0)
                throw new FormTemplateException($"{unknown[0]} is part of the return but has no place in the packet.");

            foreach (var entry in AttachmentOrder.SelectMany(form => data.Forms.Where(f => f.Form == form)))
            {
                var form = entry.Form;
                var values = entry.Values;

                var formMap = map.For(form) ?? throw new FormTemplateException($"The {map.TaxYear} field map has no entry for {form}.");
                var template = _templates.Get(data.TaxYear, formMap.Template)
                               ?? throw new FormTemplateException($"The {data.TaxYear} PDF for {form} ({formMap.Template}) is not installed.");

                var document = Fill(template, formMap, values, form);
                Flatten(document);
                filled.Add(document);

                // Pages can only be imported from a document opened in Import mode, so round-trip the filled form.
                using var temp = new MemoryStream();
                document.Save(temp, false);
                temp.Position = 0;
                var imported = PdfReader.Open(temp, PdfDocumentOpenMode.Import);
                filled.Add(imported);
                foreach (PdfPage page in imported.Pages)
                    output.AddPage(page);
            }

            MailingSheet.Render(output, data.Mailing, _whereToFile);

            using var stream = new MemoryStream();
            output.Save(stream, false);
            return stream.ToArray();
        }
        finally
        {
            foreach (var document in filled) document.Dispose();
        }
    }

    internal static PdfDocument Fill(byte[] template, FormFieldMap map, FormValues values, TaxFormConstants form)
    {
        FontSetup.Ensure();
        var document = PdfReader.Open(new MemoryStream(template), PdfDocumentOpenMode.Modify);
        var acroForm = document.AcroForm ?? throw new FormTemplateException($"The {form} PDF has no fillable fields.");

        // The IRS PDFs carry XFA data. Adobe would draw the form from it and ignore the values written here, so drop it
        // and let every viewer use the plain AcroForm fields.
        acroForm.Elements.Remove("/XFA");

        foreach (var (key, text) in values.Text)
        {
            var field = FindField(acroForm, map, key, form);
            switch (field)
            {
                case PdfTextField textField:
                    textField.ReadOnly = false; // a few IRS fields are flagged read-only in the template; the whole form is locked again below
                    textField.Value = new PdfString(text);
                    break;
                default:
                    throw new FormTemplateException($"Field for {key} on {form} is not a text field.");
            }
        }

        foreach (var key in values.Checked)
        {
            Tick(FindField(acroForm, map, key, form), key, form);
        }

        // Read-only so the printed packet cannot be edited by accident; the filer signs in ink.
        foreach (var (_, field) in Walk(acroForm.Fields, ""))
            field.ReadOnly = true;

        return document;
    }

    /// <summary>
    /// Draws every filled field onto its page and removes the fields. Importing a form's pages into the packet drops the
    /// AcroForm, and viewers disagree on whether they draw a value that has no appearance stream (Chrome and Preview do not),
    /// so the packet carries plain page content: what is on screen is what prints.
    /// </summary>
    internal static void Flatten(PdfDocument document)
    {
        FontSetup.Ensure();
        foreach (PdfPage page in document.Pages)
        {
            var widgets = new List<PdfAnnotation>();
            for (var i = 0; i < page.Annotations.Count; i++)
                if (page.Annotations[i].Elements.GetName("/Subtype") == "/Widget")
                    widgets.Add(page.Annotations[i]);

            using (var graphics = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
            {
                foreach (var widget in widgets)
                    DrawWidget(graphics, page, widget);
            }

            foreach (var widget in widgets)
                page.Annotations.Remove(widget);
        }
    }

    private static void DrawWidget(XGraphics graphics, PdfPage page, PdfAnnotation widget)
    {
        var rect = widget.Rectangle;
        var x = rect.X1;
        var y = page.Height.Point - rect.Y2;
        var width = rect.X2 - rect.X1;
        var height = rect.Y2 - rect.Y1;
        if (width <= 0 || height <= 0) return;

        var type = Inherited(widget, "/FT")?.ToString();
        if (type == "/Btn")
        {
            var state = widget.Elements.GetName("/AS");
            if (string.IsNullOrEmpty(state) || state == "/Off") return;

            var pen = new XPen(XColors.Black, Math.Max(1.0, Math.Min(width, height) * 0.14)) { LineCap = XLineCap.Round, LineJoin = XLineJoin.Round };
            graphics.DrawLines(pen,
            [
                new XPoint(x + width * 0.18, y + height * 0.55),
                new XPoint(x + width * 0.42, y + height * 0.80),
                new XPoint(x + width * 0.84, y + height * 0.20),
            ]);
            return;
        }

        if (type != "/Tx") return;
        var value = Inherited(widget, "/V")?.ToString();
        if (string.IsNullOrEmpty(value)) return;
        value = value.TrimStart('(').TrimEnd(')');
        var text = (Inherited(widget, "/V") as PdfString)?.Value ?? value;
        if (text.Length == 0) return;

        var flags = int.TryParse(Inherited(widget, "/Ff")?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ff) ? ff : 0;
        var comb = (flags & (1 << 24)) != 0;
        var maxLength = int.TryParse(Inherited(widget, "/MaxLen")?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ml) ? ml : 0;
        var align = int.TryParse(Inherited(widget, "/Q")?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var q) ? q : 0;
        var size = DefaultSize(Inherited(widget, "/DA")?.ToString(), height);

        if (comb && maxLength > 0)
        {
            var font = new XFont("taxapp", size, XFontStyleEx.Regular);
            var cell = width / maxLength;
            for (var i = 0; i < text.Length && i < maxLength; i++)
                graphics.DrawString(text[i].ToString(), font, XBrushes.Black, new XRect(x + i * cell, y, cell, height), XStringFormats.Center);
            return;
        }

        var inner = width - 3;
        var fitted = new XFont("taxapp", size, XFontStyleEx.Regular);
        while (size > 5 && graphics.MeasureString(text, fitted).Width > inner)
        {
            size -= 0.5;
            fitted = new XFont("taxapp", size, XFontStyleEx.Regular);
        }

        var format = align switch { 2 => XStringFormats.CenterRight, 1 => XStringFormats.Center, _ => XStringFormats.CenterLeft };
        graphics.DrawString(text, fitted, XBrushes.Black, new XRect(x + 1.5, y, inner, height), format);
    }

    private static double DefaultSize(string? defaultAppearance, double height)
    {
        var match = defaultAppearance is null ? null : Regex.Match(defaultAppearance, @"([\d.]+)\s+Tf");
        var size = match is { Success: true } && double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var s) ? s : 0;
        return size > 0 ? Math.Min(size, height - 1) : Math.Min(9, height - 2);
    }

    /// <summary>An attribute set on the field or on one of its ancestors.</summary>
    private static PdfItem? Inherited(PdfDictionary node, string key)
    {
        for (var current = node; current is not null; current = current.Elements.GetDictionary("/Parent"))
            if (current.Elements.ContainsKey(key))
                return current.Elements[key];
        return null;
    }

    /// <summary>
    /// Turns a check box or one button of a radio group on. IRS check boxes use different on-state names ("/1", "/2", "/Yes"),
    /// so the name is read from the widget's own appearance, and the value is written to the node that owns the field type.
    /// </summary>
    private static void Tick(PdfAcroField field, string key, TaxFormConstants form)
    {
        var states = field.Elements.GetDictionary("/AP")?.Elements.GetDictionary("/N")?.Elements.Keys
                         .Where(k => k != "/Off").ToList()
                     ?? throw new FormTemplateException($"Field for {key} on {form} is not a checkbox.");
        if (states.Count != 1)
            throw new FormTemplateException($"Field for {key} on {form} does not have exactly one on-state.");

        var on = states[0];
        field.Elements.SetName("/AS", on);

        PdfDictionary node = field;
        while (!node.Elements.ContainsKey("/FT") && node.Elements.GetDictionary("/Parent") is { } parent)
            node = parent;
        node.Elements.SetName("/V", on);
    }

    private static PdfAcroField FindField(PdfAcroForm acroForm, FormFieldMap map, string key, TaxFormConstants form)
    {
        if (!map.Fields.TryGetValue(key, out var fieldName))
            throw new FormTemplateException($"The field map has no field for {key} on {form}.");

        // Match the fully qualified name first (IRS forms are hierarchical), then a flat partial name.
        PdfAcroField? partial = null;
        foreach (var (qualified, field) in Walk(acroForm.Fields, ""))
        {
            if (string.Equals(qualified, fieldName, StringComparison.Ordinal)) return field;
            if (partial is null && string.Equals(field.Name, fieldName, StringComparison.Ordinal)) partial = field;
        }

        return partial ?? throw new FormTemplateException($"The {form} PDF has no field named {fieldName} (for {key}).");
    }

    internal static PdfAcroField? FindByName(PdfDocument document, string fieldName)
        => Walk(document.AcroForm!.Fields, "").Where(x => x.Name == fieldName || x.Field.Name == fieldName).Select(x => x.Field).FirstOrDefault();

    private static IEnumerable<(string Name, PdfAcroField Field)> Walk(PdfAcroField.PdfAcroFieldCollection fields, string prefix)
    {
        for (var i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            var name = prefix.Length == 0 ? field.Name : prefix + "." + field.Name;
            yield return (name, field);
            if (field.HasKids)
                foreach (var child in Walk(field.Fields, name))
                    yield return child;
        }
    }
}
