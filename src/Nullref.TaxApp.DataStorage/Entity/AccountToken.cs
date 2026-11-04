namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// A single-use, time-limited grant for a password reset or an email verification.
/// <b>The raw token is never stored.</b> <see cref="TokenHash"/> holds the SHA-256 digest from
/// <c>SecureToken.Hash</c>, so a database leak yields no usable links (standards.md section 21). Rows are
/// kept after use (<see cref="UsedTimestamp"/>) so a second attempt reads the same as a wrong link.
/// </summary>
public class AccountToken : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        /// <summary>A SHA-256 hex digest is 64 characters; sized with room to change algorithm.</summary>
        public const int TokenHash = 200;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid UserAccountId { get; set; }

    [Required]
    [EnumConstraint(typeof(AccountTokenKindConstants))]
    public AccountTokenKindConstants Kind { get; set; } = AccountTokenKindConstants.Unknown;

    [Required]
    [MaxLength(MaxLengthValues.TokenHash)]
    // Redemption is a single seek on the hash, and it has to be unique or two requests could collide into one grant.
    [Indexed(isUnique: true)]
    public string TokenHash { get; set; } = string.Empty;

    [Required]
    public DateTime ExpiresTimestamp { get; set; }

    public DateTime? UsedTimestamp { get; set; }

    // Navigation properties
    public virtual UserAccount UserAccount { get; set; } = null!;
}
