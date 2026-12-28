namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// One saved return per account per tax year (unique composite, configured in <c>TaxReturnConfiguration</c>).
/// Any change to inputs sets <see cref="Status"/> back to Draft and leaves the saved
/// <see cref="ReturnCalculation"/> stale; the PDF prints only from a fresh calculation.
/// Routing and account numbers are encrypted by the application (<c>SecretProtector</c>) before they reach this column.
/// </summary>
public class TaxReturn : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int AddressLine1 = 100;
        public const int AddressLine2 = 100;
        public const int City = 100;
        public const int PostalCode = 10;

        /// <summary>A protected value is "keyId.nonce.tag.cipherText", about 80 characters for a 17-digit number.</summary>
        public const int RoutingNumberEncrypted = 500;
        public const int AccountNumberEncrypted = 500;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid UserAccountId { get; set; }

    [Required]
    public int TaxYear { get; set; }

    [Required]
    [EnumConstraint(typeof(TaxReturnStatusConstants))]
    public TaxReturnStatusConstants Status { get; set; } = TaxReturnStatusConstants.Draft;

    [Required]
    [EnumConstraint(typeof(FilingStatusConstants))]
    public FilingStatusConstants FilingStatus { get; set; } = FilingStatusConstants.Unknown;

    /// <summary>jsonb. Mapped with PropertyJsonNeverNull in <c>TaxReturnConfiguration</c>.</summary>
    [Required]
    public EligibilityAnswers EligibilityAnswers { get; set; } = new();

    /// <summary>Non-itemizer cash gifts to charity; the cap ($1,000, $2,000 joint) is enforced by the engine and the model.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal CharitableCashGifts { get; set; }

    /// <summary>Estimated tax payments made for the year plus any prior-year overpayment applied (Form 1040 line 26).</summary>
    [Required]
    [Precision(12, 2)]
    public decimal EstimatedPayments { get; set; }

    /// <summary>Student loan interest paid in the year (Form 1098-E); the engine caps and phases out the deduction.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal StudentLoanInterest { get; set; }

    /// <summary>Short-term capital loss carried from last year (Schedule D line 6), entered as a positive amount.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal ShortTermCapitalLossCarryover { get; set; }

    /// <summary>Long-term capital loss carried from last year (Schedule D line 14), entered as a positive amount.</summary>
    [Required]
    [Precision(12, 2)]
    public decimal LongTermCapitalLossCarryover { get; set; }

    /// <summary>Year the spouse died; set only for a qualifying surviving spouse, who must have lost a spouse in one of the two previous years.</summary>
    public int? SpouseYearOfDeath { get; set; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(MaxLengthValues.AddressLine1)]
    public string AddressLine1 { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.AddressLine2)]
    public string? AddressLine2 { get; set; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(MaxLengthValues.City)]
    public string City { get; set; } = string.Empty;

    [Required]
    [EnumConstraint(typeof(UsStateConstants))]
    public UsStateConstants State { get; set; } = UsStateConstants.Unknown;

    [Required(AllowEmptyStrings = true)]
    [MaxLength(MaxLengthValues.PostalCode)]
    public string PostalCode { get; set; } = string.Empty;

    [MaxLength(MaxLengthValues.RoutingNumberEncrypted)]
    public string? RoutingNumberEncrypted { get; set; }

    [MaxLength(MaxLengthValues.AccountNumberEncrypted)]
    public string? AccountNumberEncrypted { get; set; }

    // Navigation properties
    public virtual UserAccount UserAccount { get; set; } = null!;
    public virtual ICollection<Filer> FilerList { get; set; } = [];
    public virtual ICollection<Dependent> DependentList { get; set; } = [];
    public virtual ICollection<W2> W2List { get; set; } = [];
    public virtual ICollection<IncomeDocument> IncomeDocumentList { get; set; } = [];
    public virtual ICollection<ReturnCalculation> ReturnCalculationList { get; set; } = [];
}
