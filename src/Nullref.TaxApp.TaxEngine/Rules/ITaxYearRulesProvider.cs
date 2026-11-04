using System.Reflection;
using System.Text.Json;

namespace Nullref.TaxApp.TaxEngine.Rules;

public interface ITaxYearRulesProvider
{
    /// <summary>The validated rules for a tax year. Throws <see cref="ReturnInputException"/> for a year the app has no rules for.</summary>
    TaxYearRules Get(int taxYear);

    IReadOnlyCollection<int> SupportedTaxYears { get; }
}

/// <summary>
/// Loads every <c>TaxYearNNNN.json</c> embedded in the engine once, validates it and fails fast on
/// any problem, so a bad rules file stops the API at startup instead of producing a wrong return.
/// </summary>
public sealed class TaxYearRulesProvider : ITaxYearRulesProvider
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    private readonly Dictionary<int, TaxYearRules> _rules;

    public TaxYearRulesProvider() : this(LoadEmbedded())
    {
    }

    public TaxYearRulesProvider(IEnumerable<TaxYearRules> rules)
    {
        _rules = [];
        foreach (var item in rules)
        {
            TaxYearRulesValidator.ThrowIfInvalid(item);
            _rules[item.TaxYear] = item;
        }
    }

    public IReadOnlyCollection<int> SupportedTaxYears => _rules.Keys;

    public TaxYearRules Get(int taxYear)
        => _rules.TryGetValue(taxYear, out var rules)
            ? rules
            : throw new ReturnInputException($"No tax rules are available for tax year {taxYear}.");

    public static TaxYearRules Parse(string json)
        => JsonSerializer.Deserialize<TaxYearRules>(json, JsonOptions)
           ?? throw new InvalidOperationException("Tax year rules file is empty.");

    private static IEnumerable<TaxYearRules> LoadEmbedded()
    {
        var assembly = typeof(TaxYearRulesProvider).Assembly;
        var names = assembly.GetManifestResourceNames()
            .Where(n => n.Contains("TaxYear", StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (names.Count == 0)
            throw new InvalidOperationException("No embedded TaxYear*.json rules files were found.");

        foreach (var name in names)
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            yield return Parse(reader.ReadToEnd());
        }
    }
}
