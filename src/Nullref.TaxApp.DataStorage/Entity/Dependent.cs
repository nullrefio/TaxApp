namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// A dependent claimed on the return. The wizard asks for the first name and the print step collects
/// the last name and SSN, so <see cref="LastName"/> may still be empty on a draft.
/// </summary>
public class Dependent : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int FirstName = 100;
        public const int LastName = 100;
        public const int SsnEncrypted = 500;
        public const int SsnLast4 = 4;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid TaxReturnId { get; set; }

    [Required]
    [MaxLength(MaxLengthValues.FirstName)]
    public string FirstName { get; set; } = string.Empty;

    [Required(AllowEmptyStrings = true)]
    [MaxLength(MaxLengthValues.LastName)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    public DateTime DateOfBirth { get; set; }

    [Required]
    [EnumConstraint(typeof(DependentRelationshipConstants))]
    public DependentRelationshipConstants Relationship { get; set; } = DependentRelationshipConstants.Unknown;

    /// <summary>The wizard asks "more than half the year"; the column keeps the months so the question can be refined later.</summary>
    [Required]
    public int MonthsLivedWithFiler { get; set; }

    /// <summary>Whether the dependent has an SSN valid for work, which decides Child Tax Credit versus Credit for Other Dependents.</summary>
    [Required]
    public bool HasWorkValidSsn { get; set; }

    [MaxLength(MaxLengthValues.SsnEncrypted)]
    public string? SsnEncrypted { get; set; }

    [MaxLength(MaxLengthValues.SsnLast4)]
    public string? SsnLast4 { get; set; }

    // Navigation properties
    public virtual TaxReturn TaxReturn { get; set; } = null!;
}
