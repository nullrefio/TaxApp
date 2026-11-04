using System.Text.Json;
using Nullref.TaxApp.Domain.Types;

namespace Nullref.TaxApp.Forms;

/// <summary>The IRS processing-center address per state, with and without a payment. Loaded from <c>WhereToFile&lt;year&gt;.json</c>.</summary>
public sealed class WhereToFile
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public int TaxYear { get; set; }
    public string Status { get; set; } = "unpopulated";
    public List<ProcessingCenter> Centers { get; set; } = [];

    public ProcessingCenter? Find(UsStateConstants state)
        => Centers.FirstOrDefault(c => c.States.Contains(state.ToString(), StringComparer.OrdinalIgnoreCase));

    public static WhereToFile Parse(string json)
        => JsonSerializer.Deserialize<WhereToFile>(json, JsonOptions) ?? throw new InvalidOperationException("Where-to-file data is empty.");

    public static WhereToFile LoadEmbedded(int taxYear)
    {
        var assembly = typeof(WhereToFile).Assembly;
        var name = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith($"WhereToFile{taxYear}.json", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No where-to-file data is embedded for tax year {taxYear}.");

        using var stream = assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }
}

public sealed class ProcessingCenter
{
    /// <summary>State codes (for example "TX") that mail to this center.</summary>
    public List<string> States { get; set; } = [];

    public List<string> AddressWithoutPayment { get; set; } = [];
    public List<string> AddressWithPayment { get; set; } = [];
}
