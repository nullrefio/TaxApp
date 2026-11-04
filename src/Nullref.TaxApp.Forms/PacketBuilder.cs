using PdfSharp.Fonts;
using PdfSharp.Pdf;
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
        [TaxFormConstants.Form1040, TaxFormConstants.Schedule1A, TaxFormConstants.Schedule8812];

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
            foreach (var form in AttachmentOrder)
            {
                if (!data.Forms.TryGetValue(form, out var values)) continue;

                var formMap = map.For(form) ?? throw new FormTemplateException($"The {map.TaxYear} field map has no entry for {form}.");
                var template = _templates.Get(data.TaxYear, formMap.Template)
                               ?? throw new FormTemplateException($"The {data.TaxYear} PDF for {form} ({formMap.Template}) is not installed.");

                var document = Fill(template, formMap, values, form);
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

        foreach (var (key, text) in values.Text)
        {
            var field = FindField(acroForm, map, key, form);
            switch (field)
            {
                case PdfTextField textField:
                    textField.Value = new PdfString(text);
                    break;
                default:
                    throw new FormTemplateException($"Field for {key} on {form} is not a text field.");
            }
        }

        foreach (var key in values.Checked)
        {
            var field = FindField(acroForm, map, key, form);
            if (field is not PdfCheckBoxField box)
                throw new FormTemplateException($"Field for {key} on {form} is not a checkbox.");
            box.Checked = true;
        }

        // Read-only so the printed packet cannot be edited by accident; the filer signs in ink.
        foreach (var (_, field) in Walk(acroForm.Fields, ""))
            field.ReadOnly = true;

        return document;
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
