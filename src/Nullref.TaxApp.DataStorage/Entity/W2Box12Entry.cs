namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>One code and amount from W-2 box 12 (boxes 12a to 12d). The service allows up to four per W-2.</summary>
public class W2Box12Entry : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid W2Id { get; set; }

    [Required]
    [EnumConstraint(typeof(Box12CodeConstants))]
    public Box12CodeConstants Code { get; set; } = Box12CodeConstants.Unknown;

    [Required]
    [Precision(12, 2)]
    public decimal Amount { get; set; }

    // Navigation properties
    public virtual W2 W2 { get; set; } = null!;
}
