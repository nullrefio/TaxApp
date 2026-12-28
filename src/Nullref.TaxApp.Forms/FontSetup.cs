using PdfSharp.Fonts;

namespace Nullref.TaxApp.Forms;

/// <summary>
/// PDFsharp's core build needs fonts for the mailing sheet. On Windows it can use the system fonts; elsewhere a
/// resolver over the common Linux font folders is installed. Idempotent.
/// </summary>
internal static class FontSetup
{
    private static readonly object Gate = new();
    private static bool _done;

    public static void Ensure()
    {
        lock (Gate)
        {
            if (_done) return;

            if (GlobalFontSettings.FontResolver is null)
            {
                GlobalFontSettings.FontResolver = new FolderFontResolver();
            }

            _done = true;
        }
    }
}

internal sealed class FolderFontResolver : IFontResolver
{
    private static readonly string[] Folders =
        ["/usr/share/fonts", "/usr/local/share/fonts", "/Library/Fonts", "/System/Library/Fonts"];

    private static readonly string[] Preferred = ["DejaVuSans", "LiberationSans", "Arial", "Helvetica"];

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
        => new FontResolverInfo(Key(isBold));

    public byte[]? GetFont(string faceName)
    {
        var bold = faceName.EndsWith("-bold", StringComparison.Ordinal);
        if (OperatingSystem.IsWindows())
        {
            var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), bold ? "arialbd.ttf" : "arial.ttf");
            if (File.Exists(path)) return File.ReadAllBytes(path);
        }
        foreach (var folder in Folders.Where(Directory.Exists))
        {
            var files = Directory.EnumerateFiles(folder, "*.ttf", SearchOption.AllDirectories).ToList();
            foreach (var family in Preferred)
            {
                var match = files.FirstOrDefault(f =>
                {
                    var name = Path.GetFileNameWithoutExtension(f);
                    return name.StartsWith(family, StringComparison.OrdinalIgnoreCase)
                           && name.Contains("bold", StringComparison.OrdinalIgnoreCase) == bold
                           && !name.Contains("oblique", StringComparison.OrdinalIgnoreCase)
                           && !name.Contains("italic", StringComparison.OrdinalIgnoreCase)
                           && !name.Contains("mono", StringComparison.OrdinalIgnoreCase)
                           && !name.Contains("condensed", StringComparison.OrdinalIgnoreCase)
                           && !name.Contains("light", StringComparison.OrdinalIgnoreCase);
                });
                if (match is not null) return File.ReadAllBytes(match);
            }
        }

        throw new InvalidOperationException("No TrueType font was found for the mailing sheet. Install a font package such as fonts-dejavu-core.");
    }

    private static string Key(bool bold) => bold ? "taxapp-bold" : "taxapp-regular";
}
