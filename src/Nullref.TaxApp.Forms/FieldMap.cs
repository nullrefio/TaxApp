using System.Reflection;
using System.Text.Json;

namespace Nullref.TaxApp.Forms;

/// <summary>
/// Per-year map from engine keys to the AcroForm field names inside the IRS PDFs. The 2026 forms were drafts when
/// this was written, so the shipped map is empty and marked "unmapped"; filling it in is part of the yearly update.
/// </summary>
public sealed class FieldMap
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public int TaxYear { get; set; }

    /// <summary>"unmapped" until every field name has been copied from the final PDFs, then "final".</summary>
    public string Status { get; set; } = "unmapped";

    public Dictionary<string, FormFieldMap> Forms { get; set; } = [];

    public FormFieldMap? For(TaxFormConstants form) => Forms.GetValueOrDefault(form.ToString());

    public static FieldMap Parse(string json)
        => JsonSerializer.Deserialize<FieldMap>(json, JsonOptions) ?? throw new InvalidOperationException("Field map is empty.");

    public static FieldMap LoadEmbedded(int taxYear)
    {
        var assembly = typeof(FieldMap).Assembly;
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith($"FieldMap{taxYear}.json", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No field map is embedded for tax year {taxYear}.");

        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }
}

public sealed class FormFieldMap
{
    /// <summary>File name of the template inside <c>Templates\&lt;year&gt;\</c>.</summary>
    public string Template { get; set; } = string.Empty;

    /// <summary>Engine or header key to the full AcroForm field name.</summary>
    public Dictionary<string, string> Fields { get; set; } = [];
}
