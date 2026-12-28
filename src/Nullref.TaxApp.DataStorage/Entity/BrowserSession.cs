namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// What a visitor does before they have an account: the answers to the "can we do your taxes?" questions and the W-2 values they
/// confirm. No uploaded file is ever kept. The browser holds a random 256-bit token; <b>only its SHA-256 hash is stored</b> (<see cref="TokenHash"/>), so a
/// database leak yields no usable sessions. When the visitor makes or signs in to an account the session is claimed:
/// <see cref="UserAccountId"/> is set and the rows stay linked to it. A session nobody claims is temporary and is deleted by a
/// later clean-up job using <see cref="AuditableEntityBase.CreatedTimestamp"/> and <see cref="ExpiresTimestamp"/>.
/// </summary>
public class BrowserSession : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        /// <summary>A SHA-256 hex digest is 64 characters; sized with room to change algorithm.</summary>
        public const int TokenHash = 200;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [MaxLength(MaxLengthValues.TokenHash)]
    // Every request is a single seek on the hash, and it has to be unique so two tokens never share a session.
    [Indexed(isUnique: true)]
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>Last time the browser used the session. The expiry slides forward from here.</summary>
    [Required]
    public DateTime LastSeenTimestamp { get; set; }

    /// <summary>After this the session is treated as gone. Moved forward on use until the session is claimed.</summary>
    [Required]
    [Indexed]
    public DateTime ExpiresTimestamp { get; set; }

    /// <summary>jsonb. Mapped with PropertyJsonNeverNull in <c>BrowserSessionConfiguration</c>.</summary>
    [Required]
    public BrowserSessionAnswers Answers { get; set; } = new();

    /// <summary>The account that took this session over. Null while the visitor is anonymous.</summary>
    [Indexed]
    public Guid? UserAccountId { get; set; }

    public DateTime? ClaimedTimestamp { get; set; }

    // Navigation properties
    public virtual UserAccount? UserAccount { get; set; }
    public virtual ICollection<BrowserSessionW2> BrowserSessionW2List { get; set; } = [];
}
