using PdfSharp.Pdf.IO;

namespace Nullref.TaxApp.Forms.Tests;

/// <summary>
/// Writes each 2025 form with every mapped field filled with its own key, so the map can be checked by eye.
/// Runs only when FORMS_PROBE_DIR is set.
/// </summary>
public class MapProbeTests
{
    [Fact]
    public void Write_probe_pdfs_when_asked()
    {
        var dir = Environment.GetEnvironmentVariable("FORMS_PROBE_DIR");
        if (string.IsNullOrEmpty(dir)) return;

        Directory.CreateDirectory(dir);
        var map = FieldMap.LoadEmbedded(2025);
        var templates = new EmbeddedFormTemplateProvider();
        foreach (var (name, formMap) in map.Forms)
        {
            var values = new FormValues();
            foreach (var key in formMap.Fields.Keys)
            {
                var checkbox = System.Text.RegularExpressions.Regex.IsMatch(key, @"^C(\d|\.)") || key.StartsWith("Header.FilingStatus") ||
                               key.Contains("Dependent") && (key.EndsWith("Credit") || key.EndsWith("Year") || key.EndsWith("InUs") || key.EndsWith("Student") || key.EndsWith("Disabled"));
                if (checkbox) values.Checked.Add(key);
                else values.Text[key] = key.Replace("Header.", "").Replace("Dependent", "D");
            }

            var bytes = templates.Get(2025, formMap.Template)!;
            using var document = PacketBuilder.Fill(bytes, formMap, values, Enum.Parse<TaxFormConstants>(name));
            document.Save(Path.Combine(dir, name + ".pdf"));
        }
    }
}
