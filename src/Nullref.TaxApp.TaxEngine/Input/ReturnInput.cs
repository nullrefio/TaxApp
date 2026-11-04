namespace Nullref.TaxApp.TaxEngine.Input;

/// <summary>Everything the engine needs from a saved return. Plain records, no database types.</summary>
public sealed record ReturnInput(
    int TaxYear,
    FilingStatusConstants FilingStatus,
    IReadOnlyList<FilerInput> Filers,
    IReadOnlyList<DependentInput> Dependents,
    IReadOnlyList<W2Input> W2s,
    decimal CharitableCashGifts,
    decimal EstimatedPayments = 0m,
    int? SpouseYearOfDeath = null,
    IReadOnlyList<HsaInput>? HsaAccounts = null,
    IncomeDocumentsInput? IncomeDocuments = null,
    IReadOnlyList<RetirementSavingInput>? RetirementSavings = null,
    decimal StudentLoanInterest = 0m,
    decimal ShortTermCapitalLossCarryover = 0m,
    decimal LongTermCapitalLossCarryover = 0m);

/// <param name="IsFullTimeStudent">A full-time student for at least five months; they cannot take the Saver's Credit.</param>
/// <param name="HasWorkValidSsn">The Social Security number is valid for work; the Earned Income Credit needs it for every filer.</param>
/// <param name="CanBeClaimedAsDependent">Someone else can claim this person; they get the dependent standard deduction.</param>
/// <param name="IsEligibleEducator">A K-12 teacher, instructor, counselor, principal or aide for at least 900 hours.</param>
/// <param name="EducatorExpenses">Unreimbursed classroom expenses paid by an eligible educator.</param>
public sealed record FilerInput(
    FilerRoleConstants Role,
    DateOnly DateOfBirth,
    bool IsBlind,
    bool CanBeClaimedAsDependent = false,
    bool IsEligibleEducator = false,
    decimal EducatorExpenses = 0m,
    bool IsFullTimeStudent = false,
    bool HasWorkValidSsn = true,
    EducationInput? Education = null);

public sealed record DependentInput(
    DateOnly DateOfBirth,
    DependentRelationshipConstants Relationship,
    int MonthsLivedWithFiler,
    bool HasWorkValidSsn,
    bool IsFullTimeStudent = false,
    bool IsPermanentlyDisabled = false,
    bool CouldBeClaimedByOther = false,
    EducationInput? Education = null,
    decimal DependentCareExpenses = 0m);

/// <param name="MonthlyCoverage">Twelve entries, January first.</param>
/// <param name="PersonalContributions">Contributions made outside payroll, including by others for this person.</param>
/// <param name="Distributions">Form 1099-SA box 1 for normal distributions.</param>
/// <param name="QualifiedExpensesPaid">Qualified medical expenses paid from those distributions.</param>
/// <param name="FamilyLimitShare">This person's share (0 to 1) of the family limit when both spouses have an HSA and either has family coverage.</param>
public sealed record HsaInput(
    FilerRoleConstants Role,
    IReadOnlyList<HsaCoverageConstants> MonthlyCoverage,
    decimal PersonalContributions,
    decimal Distributions,
    decimal QualifiedExpensesPaid,
    decimal FamilyLimitShare,
    bool IsDisabled);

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
    IReadOnlyList<Box12Input> Box12Entries,
    bool IsRetirementPlan = false);

/// <summary>IRA contributions for one person: traditional (maybe deductible) and Roth, plus retirement distributions taken in the Saver's Credit testing period before this year.</summary>
/// <param name="TestingPeriodDistributions">Retirement plan and IRA distributions received in the two years before this one, and by the filing due date after it.</param>
public sealed record RetirementSavingInput(
    FilerRoleConstants Role,
    decimal TraditionalIraContribution,
    decimal RothIraContribution,
    decimal TestingPeriodDistributions);

/// <summary>Tuition and fees for one student (Form 1098-T), for the American Opportunity or Lifetime Learning Credit.</summary>
/// <param name="QualifiedExpenses">Qualified tuition and related expenses paid for the year.</param>
/// <param name="TaxFreeAssistance">Tax-free scholarships, grants and employer help that pay for those expenses.</param>
/// <param name="ClaimsAotc">The student meets all the American Opportunity Credit conditions (first four years, half-time, no drug felony, claimed fewer than four times); otherwise the Lifetime Learning Credit.</param>
public sealed record EducationInput(decimal QualifiedExpenses, decimal TaxFreeAssistance, bool ClaimsAotc);
