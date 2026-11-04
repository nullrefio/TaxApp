namespace Nullref.TaxApp.Infrastructure.Security;

public interface ISecretProtector
{
    string Protect(string plainText);
    string Unprotect(string protectedValue);
}

/// <summary>
/// AES-256-GCM for SSNs and bank numbers. A protected value is "keyId.nonce.tag.cipherText" with base64 parts.
/// The key id is also bound in as associated data, so a value cannot be re-labelled to a different key.
/// A tampered value, a wrong key or an unknown key id throws CryptographicException.
/// </summary>
public sealed class SecretProtector : ISecretProtector
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly string _currentKeyId;
    private readonly IReadOnlyDictionary<string, byte[]> _keys;

    public SecretProtector(string currentKeyId, IReadOnlyDictionary<string, byte[]> keys)
    {
        ArgumentException.ThrowIfNullOrEmpty(currentKeyId);
        ArgumentNullException.ThrowIfNull(keys);
        if (currentKeyId.Contains('.')) throw new ArgumentException("Key id cannot contain '.'", nameof(currentKeyId));
        if (!keys.ContainsKey(currentKeyId)) throw new ArgumentException("The current key id has no key.", nameof(keys));
        foreach (var key in keys.Values)
        {
            if (key.Length != KeySize) throw new ArgumentException($"Every key must be {KeySize} bytes.", nameof(keys));
        }

        _currentKeyId = currentKeyId;
        _keys = keys;
    }

    public static SecretProtector FromSettings(DataProtectionSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (string.IsNullOrEmpty(settings.Key)) throw new InvalidOperationException("DataProtection:Key not configured");

        var keys = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var (id, value) in settings.RetiredKeys) keys[id] = Convert.FromBase64String(value);
        keys[settings.KeyId] = Convert.FromBase64String(settings.Key);

        return new SecretProtector(settings.KeyId, keys);
    }

    public string Protect(string plainText)
    {
        ArgumentNullException.ThrowIfNull(plainText);

        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var plain = Encoding.UTF8.GetBytes(plainText);
        var cipher = new byte[plain.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(_keys[_currentKeyId], TagSize);
        aes.Encrypt(nonce, plain, cipher, tag, Encoding.UTF8.GetBytes(_currentKeyId));

        return $"{_currentKeyId}.{Convert.ToBase64String(nonce)}.{Convert.ToBase64String(tag)}.{Convert.ToBase64String(cipher)}";
    }

    public string Unprotect(string protectedValue)
    {
        ArgumentException.ThrowIfNullOrEmpty(protectedValue);

        var parts = protectedValue.Split('.');
        if (parts.Length != 4) throw new CryptographicException("Protected value is malformed.");
        if (!_keys.TryGetValue(parts[0], out var key)) throw new CryptographicException("Protected value uses an unknown key id.");

        try
        {
            var nonce = Convert.FromBase64String(parts[1]);
            var tag = Convert.FromBase64String(parts[2]);
            var cipher = Convert.FromBase64String(parts[3]);
            var plain = new byte[cipher.Length];

            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, cipher, tag, plain, Encoding.UTF8.GetBytes(parts[0]));
            return Encoding.UTF8.GetString(plain);
        }
        catch (FormatException ex)
        {
            throw new CryptographicException("Protected value is malformed.", ex);
        }
    }
}
