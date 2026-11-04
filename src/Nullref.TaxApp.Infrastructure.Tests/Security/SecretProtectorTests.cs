using System.Security.Cryptography;
using Nullref.TaxApp.Infrastructure.Security;
using Xunit;

namespace Nullref.TaxApp.Infrastructure.Tests.Security;

public class SecretProtectorTests
{
    private static string NewKey() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private static SecretProtector Create(string keyId, string key, Dictionary<string, string>? retired = null)
        => SecretProtector.FromSettings(new DataProtectionSettings { KeyId = keyId, Key = key, RetiredKeys = retired ?? [] });

    [Fact]
    public void Protect_then_Unprotect_round_trips()
    {
        var protector = Create("1", NewKey());
        var cipher = protector.Protect("900-12-3456");
        Assert.DoesNotContain("900-12-3456", cipher);
        Assert.Equal("900-12-3456", protector.Unprotect(cipher));
    }

    [Fact]
    public void Protect_is_not_deterministic()
    {
        var protector = Create("1", NewKey());
        Assert.NotEqual(protector.Protect("same"), protector.Protect("same"));
    }

    [Fact]
    public void Unprotect_rejects_tampered_cipher_text()
    {
        var protector = Create("1", NewKey());
        var parts = protector.Protect("secret").Split('.');
        var bytes = Convert.FromBase64String(parts[^1]);
        bytes[0] ^= 0xFF;
        parts[^1] = Convert.ToBase64String(bytes);

        Assert.ThrowsAny<Exception>(() => protector.Unprotect(string.Join('.', parts)));
    }

    [Fact]
    public void Unprotect_rejects_a_different_key()
    {
        var cipher = Create("1", NewKey()).Protect("secret");
        Assert.ThrowsAny<Exception>(() => Create("1", NewKey()).Unprotect(cipher));
    }

    [Fact]
    public void Retired_key_still_decrypts_after_rotation()
    {
        var oldKey = NewKey();
        var cipher = Create("1", oldKey).Protect("secret");

        var rotated = Create("2", NewKey(), new Dictionary<string, string> { ["1"] = oldKey });

        Assert.Equal("secret", rotated.Unprotect(cipher));
        Assert.StartsWith("2.", rotated.Protect("secret"));
    }

    [Fact]
    public void FromSettings_requires_a_key()
        => Assert.Throws<InvalidOperationException>(() => SecretProtector.FromSettings(new DataProtectionSettings()));
}
