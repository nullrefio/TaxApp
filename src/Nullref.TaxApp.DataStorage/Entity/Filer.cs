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
}
