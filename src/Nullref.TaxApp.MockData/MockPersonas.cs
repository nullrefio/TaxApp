using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nullref.TaxApp.MockData;

/// <summary>
/// The demo people and their W-2s, read from <c>mock-returns/personas.json</c> and <c>mock-returns/manifest.json</c>,
/// which are embedded in this assembly. The same files describe the mock W-2 PDFs in <c>mock-returns/</c>, so a seeded return and
/// the PDF a demo user would upload always agree. Regenerate both with <c>mock-returns/generate_w2s.py</c>.
/// </summary>
internal sealed class MockPersonas
{
    private const string PersonasResource = "mock-returns.personas.json";
    private const string ManifestResource = "mock-returns.manifest.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly List<MockPerson> _people;
    private readonly List<MockW2Document> _documents;

    private MockPersonas(List<MockPerson> people, List<MockW2Document> documents)
    {
        _people = people;
        _documents = documents;
    }

    public static MockPersonas Load()
        => new(Read<MockPerson>(PersonasResource), Read<MockW2Document>(ManifestResource));

    /// <summary>Everyone on one demo account's return: the primary filer first, then the spouse if there is one.</summary>
    public IReadOnlyList<MockPerson> PeopleFor(string email)
        => _people
            .Where(x => string.Equals(x.Email, email, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Role == "primary" ? 0 : 1)
            .ToList();

    /// <summary>The W-2 that employer issued to this person for the tax year, or null if the manifest has none.</summary>
    public MockW2Document? W2For(MockPerson person, int taxYear)
        => _documents.FirstOrDefault(x =>
            x.TaxYear == taxYear
            && x.Role == person.Role
            && string.Equals(x.User, person.Email, StringComparison.OrdinalIgnoreCase));

    private static List<T> Read<T>(string resourceName)
    {
        using var stream = typeof(MockPersonas).Assembly.GetManifestResourceStream(resourceName)
                           ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' is missing from the MockData assembly.");
        return JsonSerializer.Deserialize<List<T>>(stream, JsonOptions)
               ?? throw new InvalidOperationException($"'{resourceName}' is empty.");
    }
}

internal sealed class MockPerson
{
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string FilingStatus { get; init; } = string.Empty;
    public string Profession { get; init; } = string.Empty;
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public string Ssn { get; init; } = string.Empty;
    public string AddressLine1 { get; init; } = string.Empty;
    public string City { get; init; } = string.Empty;
    public string State { get; init; } = string.Empty;
    public string PostalCode { get; init; } = string.Empty;
    public List<MockDependent> Dependents { get; init; } = [];
}

internal sealed class MockDependent
{
    public string FirstName { get; init; } = string.Empty;
    public string LastName { get; init; } = string.Empty;
    public DateOnly DateOfBirth { get; init; }
    public string Ssn { get; init; } = string.Empty;
}

internal sealed class MockW2Document
{
    public string User { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public int TaxYear { get; init; }
    public MockW2Employer Employer { get; init; } = new();
    public MockW2Boxes Boxes { get; init; } = new();
}

internal sealed class MockW2Employer
{
    public string Name { get; init; } = string.Empty;
    public string Ein { get; init; } = string.Empty;
}

internal sealed class MockW2Boxes
{
    [JsonPropertyName("1")] public decimal Box1 { get; init; }
    [JsonPropertyName("2")] public decimal Box2 { get; init; }
    [JsonPropertyName("3")] public decimal Box3 { get; init; }
    [JsonPropertyName("4")] public decimal Box4 { get; init; }
    [JsonPropertyName("5")] public decimal Box5 { get; init; }
    [JsonPropertyName("6")] public decimal Box6 { get; init; }
    [JsonPropertyName("12")] public List<MockBox12Entry> Box12 { get; init; } = [];
}

internal sealed class MockBox12Entry
{
    public string Code { get; init; } = string.Empty;
    public decimal Amount { get; init; }
}
