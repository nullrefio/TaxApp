using System.Reflection;

namespace Nullref.TaxApp.Forms;

public interface IFormTemplateProvider
{
    /// <summary>The template bytes, or null when the PDF is not installed for that year.</summary>
    byte[]? Get(int taxYear, string templateFileName);
}

public sealed class EmbeddedFormTemplateProvider : IFormTemplateProvider
{
    public byte[]? Get(int taxYear, string templateFileName)
    {
        var assembly = typeof(EmbeddedFormTemplateProvider).Assembly;
        // MSBuild prefixes an underscore to a folder name that starts with a digit (Templates._2025.f1040.pdf).
        var suffixes = new[] { $"Templates._{taxYear}.{templateFileName}", $"Templates.{taxYear}.{templateFileName}" };
        var name = assembly.GetManifestResourceNames().FirstOrDefault(n => suffixes.Any(s => n.EndsWith(s, StringComparison.OrdinalIgnoreCase)));
        if (name is null) return null;

        using var stream = assembly.GetManifestResourceStream(name)!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }
}

/// <summary>A form's template or field is missing; the packet cannot be built correctly, so nothing is printed.</summary>
public sealed class FormTemplateException : Exception
{
    public FormTemplateException(string message) : base(message)
    {
    }
}
