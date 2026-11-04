namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// A W-2 for one filer; a person can have several (one per employer). Box numbers follow the paper form; box 9 is
/// not on current forms, so there is no column for it. Boxes 8 and 10, the statutory employee box and any box 12 code
/// outside the year's allow-list (rules data) stop the wizard before a calculation is ever made.
/// </summary>
public class W2 : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int EmployerName = 200;
        public const int EmployerEin = 20;
        public const int Box14bOccupationCode = 10;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid TaxReturnId { get; set; }

    [Required]
    [Indexed]
    public Guid FilerId { get; set; }

    [Required]
    [MaxLength(MaxLengthValues.EmployerName)]
    public string EmployerName { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.EmployerEin)]
    public string? EmployerEin { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box1Wages { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box2FederalTaxWithheld { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box3SocialSecurityWages { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box4SocialSecurityTaxWithheld { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box5MedicareWages { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box6MedicareTaxWithheld { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box7SocialSecurityTips { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box8AllocatedTips { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal Box10DependentCareBenefits { get; set; }

    /// <summary>Box 13 statutory employee.</summary>
    [Required]
    public bool IsStatutoryEmployee { get; set; }

    /// <summary>Box 13 retirement plan: the employer offered a plan to this person. Decides whether an IRA contribution is deductible.</summary>
    [Required]
    public bool IsRetirementPlan { get; set; }

    /// <summary>Box 14b tipped occupation code, needed with box 12 code TP.</summary>
    [MaxLength(MaxLengthValues.Box14bOccupationCode)]
    public string? Box14bOccupationCode { get; set; }

    // Navigation properties
    public virtual TaxReturn TaxReturn { get; set; } = null!;
    public virtual Filer Filer { get; set; } = null!;
    public virtual ICollection<W2Box12Entry> W2Box12EntryList { get; set; } = [];
}
