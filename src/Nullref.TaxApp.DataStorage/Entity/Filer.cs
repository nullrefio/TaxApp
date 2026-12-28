namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// A person on the return: one primary filer, plus a spouse on a joint return. The full SSN is
/// encrypted in <see cref="SsnEncrypted"/> and decrypted only inside the Form service while it builds the
/// PDF; everything else, models and logs included, carries <see cref="SsnLast4"/>.
/// </summary>
public class Filer : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int FirstName = 100;
        public const int LastName = 100;
        public const int SsnEncrypted = 500;
        public const int SsnLast4 = 4;
        public const int Occupation = 100;
        public const int HsaMonthlyCoverage = 12;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid TaxReturnId { get; set; }

    [Required]
    [EnumConstraint(typeof(FilerRoleConstants))]
    public FilerRoleConstants Role { get; set; } = FilerRoleConstants.Unknown;

    [Required]
    [MaxLength(MaxLengthValues.FirstName)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(MaxLengthValues.LastName)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; set; }

    [Required]
    public bool IsBlind { get; set; }

    /// <summary>Someone else can claim this person as a dependent. Gets the dependent standard deduction; single returns only.</summary>
    [Required]
    public bool CanBeClaimedAsDependent { get; set; }

    /// <summary>A K-12 teacher, instructor, counselor, principal or aide for at least 900 hours; can deduct classroom expenses.</summary>
    [Required]
    public bool IsEligibleEducator { get; set; }

    /// <summary>Unreimbursed classroom expenses; the engine caps the deduction.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal EducatorExpenses { get; set; }

    /// <summary>A full-time student for part of five months of the year; students cannot take the Saver's Credit.</summary>
    [Required]
    public bool IsFullTimeStudent { get; set; }

    /// <summary>The Social Security number is valid for work. The Earned Income Credit needs it for every filer.</summary>
    [Required]
    public bool HasWorkValidSsn { get; set; } = true;

    /// <summary>Contributions for the tax year to a traditional IRA, including those made by the filing deadline.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal TraditionalIraContribution { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal RothIraContribution { get; set; }

    /// <summary>Retirement distributions taken in the Saver's Credit testing period; they reduce the contributions that count.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal RetirementDistributionsTestingPeriod { get; set; }

    /// <summary>Qualified tuition and related expenses paid for this person (Form 1098-T), for the education credits. 0 when there are none.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal EducationExpenses { get; set; }

    /// <summary>Tax-free scholarships, grants and employer help that paid for those expenses.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal EducationTaxFreeAssistance { get; set; }

    /// <summary>The student meets the American Opportunity Credit conditions; otherwise the Lifetime Learning Credit applies.</summary>
    [Required]
    public bool EducationClaimsAotc { get; set; }

    /// <summary>The person has a health savings account (Form 8889). The Hsa* columns below mean nothing when false.</summary>
    [Required]
    public bool HasHsa { get; set; }

    /// <summary>Twelve characters, January first: 0 not covered, 1 self-only, 2 family (<see cref="HsaCoverageConstants"/>).</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(MaxLengthValues.HsaMonthlyCoverage)]
    public string HsaMonthlyCoverage { get; set; } = string.Empty;

    [Required]
    [Precision(12, 2)]
    public decimal HsaPersonalContributions { get; set; }

    /// <summary>Form 1099-SA box 1.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal HsaDistributions { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal HsaQualifiedExpensesPaid { get; set; }

    /// <summary>This person's share (0 to 1) of the family limit when both spouses have an HSA.</summary>
    [Required]
    [Precision(5, 4)]
    public decimal HsaFamilyLimitShare { get; set; }

    [Required]
    public bool HsaIsDisabled { get; set; }

    /// <summary>Null until the print step asks for it.</summary>
    [MaxLength(MaxLengthValues.SsnEncrypted)]
    public string? SsnEncrypted { get; set; }

    [MaxLength(MaxLengthValues.SsnLast4)]
    public string? SsnLast4 { get; set; }

    /// <summary>Printed beside the signature on Form 1040.</summary>
    [MaxLength(MaxLengthValues.Occupation)]
    public string? Occupation { get; set; }

    // Navigation properties
    public virtual TaxReturn TaxReturn { get; set; } = null!;
    public virtual ICollection<W2> W2List { get; set; } = [];
    public virtual ICollection<IncomeDocument> IncomeDocumentList { get; set; } = [];
}
