namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// One 1099-INT, 1099-DIV, SSA-1099, 1099-R or 1099-G for one filer. A single table keeps the API to one "income
/// document" resource; <see cref="Kind"/> says which columns mean anything. The columns not used by a kind stay zero.
/// Boxes the engine cannot handle (1099-DIV boxes 5 and 7, an SSA-1099 lump sum) are refused by the service and never stored.
/// </summary>
public class IncomeDocument : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int PayerName = 200;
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
    [EnumConstraint(typeof(IncomeDocumentKindConstants))]
    public IncomeDocumentKindConstants Kind { get; set; } = IncomeDocumentKindConstants.Unknown;

    [Required]
    [MaxLength(MaxLengthValues.PayerName)]
    public string PayerName { get; set; } = string.Empty;

    /// <summary>1099-INT box 4, 1099-DIV box 4, SSA-1099 box 6, 1099-R box 4 or 1099-G box 4.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal FederalTaxWithheld { get; set; }

    /// <summary>1099-INT boxes 1 and 3.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal TaxableInterest { get; set; }

    /// <summary>1099-INT box 8.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal TaxExemptInterest { get; set; }

    /// <summary>1099-INT box 2.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal EarlyWithdrawalPenalty { get; set; }

    /// <summary>1099-DIV box 1a.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal OrdinaryDividends { get; set; }

    /// <summary>1099-DIV box 1b.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal QualifiedDividends { get; set; }

    /// <summary>1099-DIV box 2a.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal CapitalGainDistributions { get; set; }

    /// <summary>SSA-1099 box 5.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal NetBenefits { get; set; }

    /// <summary>1099-R: the IRA/SEP/SIMPLE box is checked.</summary>
    [Required]
    public bool IsIra { get; set; }

    /// <summary>1099-R box 1.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal GrossDistribution { get; set; }

    /// <summary>1099-R box 2a.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal TaxableAmount { get; set; }

    /// <summary>1099-R box 7.</summary>
    [Required]
    [EnumConstraint(typeof(RetirementDistributionCodeConstants))]
    public RetirementDistributionCodeConstants DistributionCode { get; set; } = RetirementDistributionCodeConstants.Unknown;

    /// <summary>1099-G box 1.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal UnemploymentAmount { get; set; }

    /// <summary>1099-B box 1d.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal Proceeds { get; set; }

    /// <summary>1099-B box 1e.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal CostBasis { get; set; }

    /// <summary>1099-B: held more than one year.</summary>
    [Required]
    public bool IsLongTerm { get; set; }

    /// <summary>1099-B box 12: the basis was reported to the IRS. A sale where it is false stops the return.</summary>
    [Required]
    public bool BasisReportedToIrs { get; set; } = true;

    /// <summary>A wash sale or any other adjustment to the sale. True stops the return.</summary>
    [Required]
    public bool HasAdjustments { get; set; }

    // Navigation properties
    public virtual TaxReturn TaxReturn { get; set; } = null!;
    public virtual Filer Filer { get; set; } = null!;
}
