namespace Nullref.TaxApp.Infrastructure.Security;

/// <summary>Opaque 256-bit URL-safe tokens for password reset and email verification. Only the hash is ever stored (standards section 21).</summary>
public static class SecureToken
{
    public const int SizeInBytes = 32;

    public static string Create() => Base64UrlEncode(RandomNumberGenerator.GetBytes(SizeInBytes));

    public static string Hash(string token)
    {
        ArgumentException.ThrowIfNullOrEmpty(token);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    public static bool Matches(string token, string storedHash)
    {
        if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(storedHash)) return false;
        return CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Hash(token)),
            Encoding.ASCII.GetBytes(storedHash.ToUpperInvariant()));
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
