namespace Nullref.TaxApp.Infrastructure.Security;

/// <summary>
/// Bound from the "DataProtection" section. Keys are base64 of 32 random bytes and come from environment
/// variables (DataProtection__Key, DataProtection__RetiredKeys__1), never from a settings file.
/// </summary>
public class DataProtectionSettings
{
    public const string SectionName = "DataProtection";

    /// <summary>Id written in front of every value encrypted with the current key. Change it when the key is rotated.</summary>
    public string KeyId { get; set; } = "1";

    /// <summary>The current key, used to encrypt and decrypt.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Earlier keys by key id, kept so values written before a rotation can still be read.</summary>
    public Dictionary<string, string> RetiredKeys { get; set; } = [];
}
