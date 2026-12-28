using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;

/// <summary>Start a return for a tax year. One per account per year.</summary>
public class CreateTaxReturnModel : AbstractValidatableModel, IModel
{
    [Required]
    [Range(2025, 2025)]
    public int TaxYear { get; set; }
}

/// <summary>
/// Household and mailing details. Routing and account numbers are write-only: they are encrypted before they are
/// stored and never come back, only a flag saying they exist.
/// </summary>
public class UpdateTaxReturnModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(FilingStatusConstants))]
    public FilingStatusConstants FilingStatus { get; set; }

    [Required]
    [Range(0, 100_000_000)]
    public decimal CharitableCashGifts { get; set; }

    [Required]
    [Range(0, 100_000_000)]
    public decimal EstimatedPayments { get; set; }

    [Required]
    [Range(0, 100_000_000)]
    public decimal StudentLoanInterest { get; set; }

    [Required]
    [Range(0, 100_000_000)]
    public decimal ShortTermCapitalLossCarryover { get; set; }

    [Required]
    [Range(0, 100_000_000)]
    public decimal LongTermCapitalLossCarryover { get; set; }

    /// <summary>Required with the qualifying surviving spouse status: the year the spouse died.</summary>
    [Range(2000, 2100)]
    public int? SpouseYearOfDeath { get; set; }

    [MaxLength(DbEntity.TaxReturn.MaxLengthValues.AddressLine1)]
    [AutoTrim]
    public string? AddressLine1 { get; set; }

    [MaxLength(DbEntity.TaxReturn.MaxLengthValues.AddressLine2)]
    [AutoTrim]
    public string? AddressLine2 { get; set; }

    [MaxLength(DbEntity.TaxReturn.MaxLengthValues.City)]
    [AutoTrim]
    public string? City { get; set; }

    [EnumDataType(typeof(UsStateConstants))]
    public UsStateConstants State { get; set; }

    [MaxLength(DbEntity.TaxReturn.MaxLengthValues.PostalCode)]
    [RegularExpression(@"^\d{5}(-\d{4})?$", ErrorMessage = "Enter a 5-digit ZIP code.")]
    [AutoTrim]
    public string? PostalCode { get; set; }

    /// <summary>Nine digits. Leave empty to keep what is stored; send an empty string with <see cref="ClearBankInfo"/> to remove it.</summary>
    [RegularExpression(@"^\d{9}$", ErrorMessage = "A routing number is 9 digits.")]
    public string? RoutingNumber { get; set; }

    [RegularExpression(@"^\d{4,17}$", ErrorMessage = "An account number is 4 to 17 digits.")]
    public string? AccountNumber { get; set; }

    public bool ClearBankInfo { get; set; }
}

[ReadOnly(true)]
public class TaxReturnListModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid TaxReturnId { get; internal set; }

    [Required]
    public int TaxYear { get; internal set; }

    [Required]
    public TaxReturnStatusConstants Status { get; internal set; }

    [Required]
    public FilingStatusConstants FilingStatus { get; internal set; }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public override string ToString() => $"{TaxYear} {Status}";
}

[ReadOnly(true)]
public class TaxReturnModel : TaxReturnListModel
{
    [Required]
    public EligibilityAnswersModel Eligibility { get; internal set; } = new();

    [Required]
    public bool IsFitConfirmed { get; internal set; }

    [Required]
    public decimal CharitableCashGifts { get; internal set; }

    [Required]
    public decimal EstimatedPayments { get; internal set; }

    [Required]
    public decimal StudentLoanInterest { get; internal set; }

    [Required]
    public decimal ShortTermCapitalLossCarryover { get; internal set; }

    [Required]
    public decimal LongTermCapitalLossCarryover { get; internal set; }

    public int? SpouseYearOfDeath { get; internal set; }

    public string? AddressLine1 { get; internal set; }
    public string? AddressLine2 { get; internal set; }
    public string? City { get; internal set; }
    public UsStateConstants State { get; internal set; }
    public string? PostalCode { get; internal set; }

    [Required]
    public bool HasDirectDeposit { get; internal set; }

    [Required]
    public List<FilerModel> Filers { get; internal set; } = [];

    [Required]
    public List<DependentModel> Dependents { get; internal set; } = [];

    [Required]
    public List<W2Model> W2s { get; internal set; } = [];

    [Required]
    public List<IncomeDocumentModel> IncomeDocuments { get; internal set; } = [];
}

/// <summary>The twelve gate checkboxes. Any true value stops the return.</summary>
public class EligibilityAnswersModel : AbstractValidatableModel, IModel
{
    public bool HasOtherIncome { get; set; }
    public bool HasMultipleW2PerPerson { get; set; }
    public bool CanBeClaimedAsDependent { get; set; }
    public bool IsMarriedFilingSeparatelyOrSurvivingSpouse { get; set; }
    public bool IsNotResidentAllYear { get; set; }
    public bool HasMarketplaceInsurance { get; set; }
    public bool HasAdjustmentsToIncome { get; set; }
    public bool HasDependentCareCosts { get; set; }
    public bool HasEducationCredit { get; set; }
    public bool IsItemizing { get; set; }
    public bool HasNewVehicleLoanInterest { get; set; }
    public bool HasEstimatedPaymentsOrAppliedRefund { get; set; }
    public bool HasForeignAccountOrTrust { get; set; }
}

[ReadOnly(true)]
public class GateStopModel : AbstractValidatableModel, IModel
{
    [Required]
    public GateReasonConstants Reason { get; internal set; }

    [Required]
    public string Title { get; internal set; } = string.Empty;

    /// <summary>The form or schedule the situation would need.</summary>
    [Required]
    public string FormsNeeded { get; internal set; } = string.Empty;
}

[ReadOnly(true)]
public class EligibilityResultModel : AbstractValidatableModel, IModel
{
    [Required]
    public bool IsEligible { get; internal set; }

    [Required]
    public List<GateStopModel> Stops { get; internal set; } = [];
}

[ReadOnly(true)]
public class FilerModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid FilerId { get; internal set; }

    [Required]
    public FilerRoleConstants Role { get; internal set; }

    [Required]
    public string FirstName { get; internal set; } = string.Empty;

    [Required]
    public string LastName { get; internal set; } = string.Empty;

    [Required]
    public LocalDate DateOfBirth { get; internal set; }

    [Required]
    public bool IsBlind { get; internal set; }

    [Required]
    public bool CanBeClaimedAsDependent { get; internal set; }

    [Required]
    public bool IsEligibleEducator { get; internal set; }

    [Required]
    public decimal EducatorExpenses { get; internal set; }

    [Required] public bool IsFullTimeStudent { get; internal set; }
    [Required] public bool HasWorkValidSsn { get; internal set; }
    [Required] public decimal TraditionalIraContribution { get; internal set; }
    [Required] public decimal RothIraContribution { get; internal set; }
    [Required] public decimal RetirementDistributionsTestingPeriod { get; internal set; }
    [Required] public decimal EducationExpenses { get; internal set; }
    [Required] public decimal EducationTaxFreeAssistance { get; internal set; }
    [Required] public bool EducationClaimsAotc { get; internal set; }

    public string? Occupation { get; internal set; }

    /// <summary>Null when the person has no HSA.</summary>
    public HsaModel? Hsa { get; internal set; }

    /// <summary>The only part of the SSN that ever leaves the server.</summary>
    public string? SsnLast4 { get; internal set; }
}

[ReadOnly(true)]
public class HsaModel : AbstractValidatableModel, IModel
{
    [Required]
    public List<HsaCoverageConstants> MonthlyCoverage { get; internal set; } = [];

    [Required] public decimal PersonalContributions { get; internal set; }
    [Required] public decimal Distributions { get; internal set; }
    [Required] public decimal QualifiedExpensesPaid { get; internal set; }
    [Required] public decimal FamilyLimitShare { get; internal set; }
    [Required] public bool IsDisabled { get; internal set; }
}

public class HsaWriteModel : AbstractValidatableModel, IModel
{
    /// <summary>Twelve entries, January first.</summary>
    [Required]
    [MinLength(12)]
    [MaxLength(12)]
    public List<HsaCoverageConstants> MonthlyCoverage { get; set; } = [];

    [Required][Range(0, 100_000_000)] public decimal PersonalContributions { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Distributions { get; set; }
    [Required][Range(0, 100_000_000)] public decimal QualifiedExpensesPaid { get; set; }

    /// <summary>Between 0 and 1. Used only when both spouses have an HSA.</summary>
    [Required][Range(0, 1)] public decimal FamilyLimitShare { get; set; } = 0.5m;

    [Required] public bool IsDisabled { get; set; }
}

public class FilerWriteModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(FilerRoleConstants))]
    public FilerRoleConstants Role { get; set; }

    [Required]
    [MaxLength(DbEntity.Filer.MaxLengthValues.FirstName)]
    [AutoTrim]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(DbEntity.Filer.MaxLengthValues.LastName)]
    [AutoTrim]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [Range(typeof(LocalDate), "1900-01-01", "2099-12-31")]
    public LocalDate DateOfBirth { get; set; }

    [Required]
    public bool IsBlind { get; set; }

    /// <summary>Someone else can claim this person. Only allowed when filing as single.</summary>
    public bool CanBeClaimedAsDependent { get; set; }

    public bool IsEligibleEducator { get; set; }

    [Range(0, 100_000_000)]
    public decimal EducatorExpenses { get; set; }

    public bool IsFullTimeStudent { get; set; }

    /// <summary>Defaults to true so a client that does not know the field keeps the old behavior.</summary>
    public bool HasWorkValidSsn { get; set; } = true;

    [Range(0, 100_000_000)]
    public decimal TraditionalIraContribution { get; set; }

    [Range(0, 100_000_000)]
    public decimal RothIraContribution { get; set; }

    [Range(0, 100_000_000)]
    public decimal RetirementDistributionsTestingPeriod { get; set; }

    [Range(0, 100_000_000)]
    public decimal EducationExpenses { get; set; }

    [Range(0, 100_000_000)]
    public decimal EducationTaxFreeAssistance { get; set; }

    public bool EducationClaimsAotc { get; set; }

    [MaxLength(DbEntity.Filer.MaxLengthValues.Occupation)]
    [AutoTrim]
    public string? Occupation { get; set; }

    /// <summary>Send null when the person has no HSA.</summary>
    public HsaWriteModel? Hsa { get; set; }

    /// <summary>Nine digits, with or without dashes. Leave empty to keep the stored value.</summary>
    [RegularExpression(@"^(\d{9}|\d{3}-\d{2}-\d{4})$", ErrorMessage = "An SSN is 9 digits.")]
    public string? Ssn { get; set; }
}

public class UpdateFilersModel : AbstractValidatableModel, IModel
{
    [Required]
    [MinLength(1)]
    [MaxLength(2)]
    public List<FilerWriteModel> Filers { get; set; } = [];
}

[ReadOnly(true)]
public class DependentModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid DependentId { get; internal set; }

    [Required]
    public string FirstName { get; internal set; } = string.Empty;

    public string LastName { get; internal set; } = string.Empty;

    [Required]
    public LocalDate DateOfBirth { get; internal set; }

    [Required]
    public DependentRelationshipConstants Relationship { get; internal set; }

    [Required]
    public int MonthsLivedWithFiler { get; internal set; }

    [Required]
    public bool HasWorkValidSsn { get; internal set; }

    [Required] public bool IsFullTimeStudent { get; internal set; }
    [Required] public bool IsPermanentlyDisabled { get; internal set; }
    [Required] public bool CouldBeClaimedByOther { get; internal set; }
    [Required] public decimal EducationExpenses { get; internal set; }
    [Required] public decimal EducationTaxFreeAssistance { get; internal set; }
    [Required] public bool EducationClaimsAotc { get; internal set; }
    [Required] public decimal DependentCareExpenses { get; internal set; }

    public string? SsnLast4 { get; internal set; }
}

public class DependentWriteModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(DbEntity.Dependent.MaxLengthValues.FirstName)]
    [AutoTrim]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(DbEntity.Dependent.MaxLengthValues.LastName)]
    [AutoTrim]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [Range(typeof(LocalDate), "1900-01-01", "2099-12-31")]
    public LocalDate DateOfBirth { get; set; }

    [Required]
    [EnumDataType(typeof(DependentRelationshipConstants))]
    public DependentRelationshipConstants Relationship { get; set; }

    [Required]
    [Range(0, 12)]
    public int MonthsLivedWithFiler { get; set; }

    [Required]
    public bool HasWorkValidSsn { get; set; }

    public bool IsFullTimeStudent { get; set; }
    public bool IsPermanentlyDisabled { get; set; }
    public bool CouldBeClaimedByOther { get; set; }

    [Range(0, 100_000_000)]
    public decimal EducationExpenses { get; set; }

    [Range(0, 100_000_000)]
    public decimal EducationTaxFreeAssistance { get; set; }

    public bool EducationClaimsAotc { get; set; }

    [Range(0, 100_000_000)]
    public decimal DependentCareExpenses { get; set; }

    [RegularExpression(@"^(\d{9}|\d{3}-\d{2}-\d{4})$", ErrorMessage = "An SSN is 9 digits.")]
    public string? Ssn { get; set; }
}

[ReadOnly(true)]
public class Box12Model : AbstractValidatableModel, IModel
{
    [Required]
    public Box12CodeConstants Code { get; internal set; }

    [Required]
    public decimal Amount { get; internal set; }
}

public class Box12WriteModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(Box12CodeConstants))]
    public Box12CodeConstants Code { get; set; }

    [Required]
    [Range(0, 100_000_000)]
    public decimal Amount { get; set; }
}

[ReadOnly(true)]
public class W2Model : AbstractValidatableModel, IModel
{
    [Required]
    public Guid W2Id { get; internal set; }

    [Required]
    public FilerRoleConstants FilerRole { get; internal set; }

    [Required]
    public string EmployerName { get; internal set; } = string.Empty;

    public string? EmployerEin { get; internal set; }

    [Required] public decimal Box1Wages { get; internal set; }
    [Required] public decimal Box2FederalTaxWithheld { get; internal set; }
    [Required] public decimal Box3SocialSecurityWages { get; internal set; }
    [Required] public decimal Box4SocialSecurityTaxWithheld { get; internal set; }
    [Required] public decimal Box5MedicareWages { get; internal set; }
    [Required] public decimal Box6MedicareTaxWithheld { get; internal set; }
    [Required] public decimal Box7SocialSecurityTips { get; internal set; }
    [Required] public decimal Box8AllocatedTips { get; internal set; }
    [Required] public decimal Box10DependentCareBenefits { get; internal set; }
    [Required] public bool IsStatutoryEmployee { get; internal set; }
    [Required] public bool IsRetirementPlan { get; internal set; }
    public string? Box14bOccupationCode { get; internal set; }

    [Required]
    public List<Box12Model> Box12Entries { get; internal set; } = [];
}

public class W2WriteModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(FilerRoleConstants))]
    public FilerRoleConstants FilerRole { get; set; }

    [Required]
    [MaxLength(DbEntity.W2.MaxLengthValues.EmployerName)]
    [AutoTrim]
    public string EmployerName { get; set; } = string.Empty;

    [MaxLength(DbEntity.W2.MaxLengthValues.EmployerEin)]
    [AutoTrim]
    public string? EmployerEin { get; set; }

    [Required][Range(0, 100_000_000)] public decimal Box1Wages { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Box2FederalTaxWithheld { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Box3SocialSecurityWages { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Box4SocialSecurityTaxWithheld { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Box5MedicareWages { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Box6MedicareTaxWithheld { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Box7SocialSecurityTips { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Box8AllocatedTips { get; set; }
    [Required][Range(0, 100_000_000)] public decimal Box10DependentCareBenefits { get; set; }
    [Required] public bool IsStatutoryEmployee { get; set; }
    [Required] public bool IsRetirementPlan { get; set; }

    [MaxLength(DbEntity.W2.MaxLengthValues.Box14bOccupationCode)]
    [AutoTrim]
    public string? Box14bOccupationCode { get; set; }

    [MaxLength(4)]
    public List<Box12WriteModel> Box12Entries { get; set; } = [];
}

[ReadOnly(true)]
public class IncomeDocumentModel : AbstractValidatableModel, IModel
{
    [Required] public Guid IncomeDocumentId { get; internal set; }
    [Required] public FilerRoleConstants FilerRole { get; internal set; }
    [Required] public IncomeDocumentKindConstants Kind { get; internal set; }
    [Required] public string PayerName { get; internal set; } = string.Empty;
    [Required] public decimal FederalTaxWithheld { get; internal set; }
    [Required] public decimal TaxableInterest { get; internal set; }
    [Required] public decimal TaxExemptInterest { get; internal set; }
    [Required] public decimal EarlyWithdrawalPenalty { get; internal set; }
    [Required] public decimal OrdinaryDividends { get; internal set; }
    [Required] public decimal QualifiedDividends { get; internal set; }
    [Required] public decimal CapitalGainDistributions { get; internal set; }
    [Required] public decimal NetBenefits { get; internal set; }
    [Required] public bool IsIra { get; internal set; }
    [Required] public decimal GrossDistribution { get; internal set; }
    [Required] public decimal TaxableAmount { get; internal set; }
    [Required] public RetirementDistributionCodeConstants DistributionCode { get; internal set; }
    [Required] public decimal UnemploymentAmount { get; internal set; }
    [Required] public decimal Proceeds { get; internal set; }
    [Required] public decimal CostBasis { get; internal set; }
    [Required] public bool IsLongTerm { get; internal set; }
    [Required] public bool BasisReportedToIrs { get; internal set; }
    [Required] public bool HasAdjustments { get; internal set; }
}

/// <summary>One income document. Only the boxes of the chosen kind are used; the rest are ignored.</summary>
public class IncomeDocumentWriteModel : AbstractValidatableModel, IModel
{
    [Required]
    [EnumDataType(typeof(FilerRoleConstants))]
    public FilerRoleConstants FilerRole { get; set; }

    [Required]
    [EnumDataType(typeof(IncomeDocumentKindConstants))]
    public IncomeDocumentKindConstants Kind { get; set; }

    [Required]
    [MaxLength(DbEntity.IncomeDocument.MaxLengthValues.PayerName)]
    [AutoTrim]
    public string PayerName { get; set; } = string.Empty;

    [Required][Range(0, 100_000_000)] public decimal FederalTaxWithheld { get; set; }

    [Required][Range(0, 100_000_000)] public decimal TaxableInterest { get; set; }
    [Required][Range(0, 100_000_000)] public decimal TaxExemptInterest { get; set; }
    [Required][Range(0, 100_000_000)] public decimal EarlyWithdrawalPenalty { get; set; }

    [Required][Range(0, 100_000_000)] public decimal OrdinaryDividends { get; set; }
    [Required][Range(0, 100_000_000)] public decimal QualifiedDividends { get; set; }
    [Required][Range(0, 100_000_000)] public decimal CapitalGainDistributions { get; set; }

    /// <summary>1099-DIV box 5. Not stored; any amount stops the return (Form 8995).</summary>
    [Required][Range(0, 100_000_000)] public decimal Section199ADividends { get; set; }

    /// <summary>1099-DIV box 7. Not stored; any amount stops the return (foreign tax credit).</summary>
    [Required][Range(0, 100_000_000)] public decimal ForeignTaxPaid { get; set; }

    [Required][Range(0, 100_000_000)] public decimal NetBenefits { get; set; }

    /// <summary>Not stored; true stops the return (Publication 915 lump-sum election).</summary>
    [Required] public bool IncludesPriorYearLumpSum { get; set; }

    [Required] public bool IsIra { get; set; }
    [Required][Range(0, 100_000_000)] public decimal GrossDistribution { get; set; }
    [Required][Range(0, 100_000_000)] public decimal TaxableAmount { get; set; }

    [Required]
    [EnumDataType(typeof(RetirementDistributionCodeConstants))]
    public RetirementDistributionCodeConstants DistributionCode { get; set; }

    [Required][Range(0, 100_000_000)] public decimal UnemploymentAmount { get; set; }

    [Required][Range(0, 100_000_000)] public decimal Proceeds { get; set; }
    [Required][Range(0, 100_000_000)] public decimal CostBasis { get; set; }
    [Required] public bool IsLongTerm { get; set; }

    /// <summary>Not stored as false: a sale whose basis was not reported to the IRS stops the return (Form 8949).</summary>
    [Required] public bool BasisReportedToIrs { get; set; } = true;

    /// <summary>Not stored as true: a wash sale or other adjustment stops the return (Form 8949).</summary>
    [Required] public bool HasAdjustments { get; set; }
}
