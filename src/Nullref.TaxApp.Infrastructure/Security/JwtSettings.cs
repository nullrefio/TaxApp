namespace Nullref.TaxApp.Infrastructure.Security;

/// <summary>Bound from the "Jwt" section. The signing key is empty in appsettings.json and set through the Jwt__SigningKey environment variable.</summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";
    public const int MinimumSigningKeyLength = 32;

    public string Issuer { get; set; } = "Nullref.TaxApp";
    public string Audience { get; set; } = "Nullref.TaxApp.Website";
    public string SigningKey { get; set; } = string.Empty;
    public int ExpirationDays { get; set; } = 7;

    public string RequireSigningKey() =>
        SigningKey.Length >= MinimumSigningKeyLength
            ? SigningKey
            : throw new InvalidOperationException($"Jwt:SigningKey not configured (at least {MinimumSigningKeyLength} characters required)");
}
