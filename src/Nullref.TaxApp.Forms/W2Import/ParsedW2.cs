namespace Nullref.TaxApp.Forms.W2Import;

/// <summary>
/// What was read from a W-2 PDF. Nothing here has been checked against the tax rules: it is only what the document says, for the
/// person to confirm. A box the parser could not read is null and has an entry in <see cref="Warnings"/>.
/// </summary>
public sealed class ParsedW2
{
    public int? TaxYear { get; init; }
    public ParsedW2Employee Employee { get; init; } = new();
    public ParsedW2Employer Employer { get; init; } = new();

    public decimal? Box1Wages { get; init; }
    public decimal? Box2FederalTaxWithheld { get; init; }
    public decimal? Box3SocialSecurityWages { get; init; }
    public decimal? Box4SocialSecurityTaxWithheld { get; init; }
    public decimal? Box5MedicareWages { get; init; }
    public decimal? Box6MedicareTaxWithheld { get; init; }
    public decimal Box7SocialSecurityTips { get; init; }
    public decimal Box8AllocatedTips { get; init; }
    public decimal Box10DependentCareBenefits { get; init; }

    public IReadOnlyList<ParsedBox12Entry> Box12Entries { get; init; } = [];
    public bool IsStatutoryEmployee { get; init; }
    public bool HasRetirementPlan { get; init; }
    public bool HasThirdPartySickPay { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = [];
}

public sealed class ParsedW2Employee
{
    public string FirstName { get; init; } = string.Empty;
    public string? MiddleInitial { get; init; }
    public string LastName { get; init; } = string.Empty;

    /// <summary>Nine digits, or null when the W-2 masks it (then <see cref="SsnLast4"/> is all that is known).</summary>
    public string? Ssn { get; init; }
    public string? SsnLast4 { get; init; }

    public string? AddressLine1 { get; init; }
    public string? City { get; init; }
    public string? State { get; init; }
    public string? PostalCode { get; init; }
}

public sealed class ParsedW2Employer
{
    public string Name { get; init; } = string.Empty;
    public string? Ein { get; init; }
    public string? AddressLine1 { get; init; }
    public string? CityStateZip { get; init; }
}

public sealed class ParsedBox12Entry
{
    public string Code { get; init; } = string.Empty;
    public decimal Amount { get; init; }
}
