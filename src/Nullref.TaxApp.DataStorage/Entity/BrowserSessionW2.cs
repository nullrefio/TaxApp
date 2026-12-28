namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// The values a visitor confirmed from a W-2 (PDF or photo) before they had an account, kept as jsonb so the website can fill in the
/// W-2 form after sign-up. The Social Security number is deliberately <b>not</b> kept in these values, not even the last
/// four digits, and the uploaded file itself is never stored.
/// </summary>
public class BrowserSessionW2 : AuditableEntityBase
{
    public readonly struct MaxLengthValues
    {
    }

    [PrimaryKeyExtended(clustered: false)]
    public Guid Id { get; internal set; } = Guid.NewGuid();

    [Required]
    [Indexed]
    public Guid BrowserSessionId { get; set; }

    /// <summary>jsonb. Mapped with PropertyJsonNeverNull in <c>BrowserSessionW2Configuration</c>.</summary>
    [Required]
    public StoredW2 Parsed { get; set; } = new();

    // Navigation properties
    public virtual BrowserSession BrowserSession { get; set; } = null!;
}
