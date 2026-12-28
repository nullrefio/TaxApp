namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// The snapshot the review screen showed. The PDF prints from it, never from a fresh run. An
/// <see cref="InputHash"/> that no longer matches the return's current inputs marks it stale.
/// </summary>
public class ReturnCalculation : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int RulesVersion = 50;

        /// <summary>A SHA-256 hex digest.</summary>
        public const int InputHash = 64;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid TaxReturnId { get; set; }

    [Required]
    public DateTime CalculatedTimestamp { get; set; } = DateTime.UtcNow;

    /// <summary>Which rules file produced this, for example "TaxYear2025".</summary>
    [Required]
    [MaxLength(MaxLengthValues.RulesVersion)]
    public string RulesVersion { get; set; } = string.Empty;

    [Required]
    [MaxLength(MaxLengthValues.InputHash)]
    public string InputHash { get; set; } = string.Empty;

    /// <summary>jsonb. Mapped with PropertyJsonNeverNull in <c>ReturnCalculationConfiguration</c>.</summary>
    [Required]
    public List<CalculationLine> Lines { get; set; } = [];

    [Required]
    [Precision(12, 2)]
    public decimal RefundAmount { get; set; }

    [Required]
    [Precision(12, 2)]
    public decimal AmountOwed { get; set; }

    // Navigation properties
    public virtual TaxReturn TaxReturn { get; set; } = null!;
}
