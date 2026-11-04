namespace Nullref.TaxApp.TaxEngine.Input;

/// <summary>Everything the engine needs from a saved return. Plain records, no database types.</summary>
public sealed record ReturnInput(
    int TaxYear,
    FilingStatusConstants FilingStatus,
    IReadOnlyList<FilerInput> Filers,
    IReadOnlyList<DependentInput> Dependents,
    IReadOnlyList<W2Input> W2s,
    decimal CharitableCashGifts);

public sealed record FilerInput(FilerRoleConstants Role, DateOnly DateOfBirth, bool IsBlind);

public sealed record DependentInput(
    DateOnly DateOfBirth,
    DependentRelationshipConstants Relationship,
    int MonthsLivedWithFiler,
    bool HasWorkValidSsn);

public sealed record Box12Input(Box12CodeConstants Code, decimal Amount);

public sealed record W2Input(
    FilerRoleConstants FilerRole,
    decimal Box1Wages,
    decimal Box2FederalTaxWithheld,
    decimal Box4SocialSecurityTaxWithheld,
    decimal Box5MedicareWages,
    decimal Box6MedicareTaxWithheld,
    decimal Box7SocialSecurityTips,
    decimal Box8AllocatedTips,
    decimal Box10DependentCareBenefits,
    bool IsStatutoryEmployee,
    string? Box14bOccupationCode,
    IReadOnlyList<Box12Input> Box12Entries);
