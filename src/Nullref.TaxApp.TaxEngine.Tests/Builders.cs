namespace Nullref.TaxApp.TaxEngine.Tests;

internal static class Builders
{
    public static readonly TaxYearRules Rules2026 = new TaxYearRulesProvider().Get(2026);

    public static FilerInput Filer(FilerRoleConstants role = FilerRoleConstants.Primary, int birthYear = 1990, bool blind = false)
        => new(role, new DateOnly(birthYear, 6, 15), blind);

    public static W2Input W2(FilerRoleConstants role, decimal wages, decimal withheld, params Box12Input[] box12)
        => new(role, wages, withheld, 0m, 0m, 0m, 0m, 0m, 0m, false, null, box12);

    public static W2Input W2WithOccupation(FilerRoleConstants role, decimal wages, decimal withheld, string occupation, params Box12Input[] box12)
        => W2(role, wages, withheld, box12) with { Box14bOccupationCode = occupation };

    /// <summary>A dependent born in <paramref name="birthYear"/>, living with the filer all year, with an SSN valid for work.</summary>
    public static DependentInput Child(int birthYear)
        => new(new DateOnly(birthYear, 3, 1), DependentRelationshipConstants.Child, 12, true);

    public static ReturnInput Return(
        FilingStatusConstants status,
        IReadOnlyList<FilerInput> filers,
        IReadOnlyList<W2Input> w2s,
        IReadOnlyList<DependentInput>? dependents = null,
        decimal gifts = 0m)
        => new(2026, status, filers, dependents ?? [], w2s, gifts);
}
