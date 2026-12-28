namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// A filer's sign-in. Email and password is the only sign-in type. Deleting an account removes every
/// return and child row; <c>ContextBase</c> turns every relationship into Restrict, so the Account
/// service deletes the children explicitly in one SaveChangesAsync.
/// </summary>
public class UserAccount : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
        public const int Email = 254;

        /// <summary>"iterations.salt.hash" from PasswordHasher is about 80 characters; sized with room to change the scheme.</summary>
        public const int PasswordHash = 300;
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [MaxLength(MaxLengthValues.Email)]
    [Indexed(isUnique: true)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(MaxLengthValues.PasswordHash)]
    public string PasswordHash { get; set; } = string.Empty;

    [Required]
    public bool IsEmailVerified { get; set; }

    public DateTime? LastLoginTimestamp { get; set; }

    // Navigation properties
    public virtual ICollection<AccountToken> AccountTokenList { get; set; } = [];
    public virtual ICollection<TaxReturn> TaxReturnList { get; set; } = [];
    public virtual ICollection<BrowserSession> BrowserSessionList { get; set; } = [];
}
