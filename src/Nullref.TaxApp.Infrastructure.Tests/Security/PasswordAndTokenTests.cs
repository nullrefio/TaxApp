using Nullref.TaxApp.Infrastructure.Security;
using Xunit;

namespace Nullref.TaxApp.Infrastructure.Tests.Security;

public class PasswordAndTokenTests
{
    [Fact]
    public void Hash_verifies_the_same_password_and_rejects_another()
    {
        var hash = PasswordHasher.Hash("correct horse battery");
        Assert.True(PasswordHasher.Verify("correct horse battery", hash));
        Assert.False(PasswordHasher.Verify("wrong horse battery", hash));
    }

    [Fact]
    public void Hash_is_salted()
        => Assert.NotEqual(PasswordHasher.Hash("same"), PasswordHasher.Hash("same"));

    [Fact]
    public void Verify_returns_false_for_malformed_hash()
        => Assert.False(PasswordHasher.Verify("x", "not-a-hash"));

    [Fact]
    public void Token_hash_matches_only_its_token()
    {
        var token = SecureToken.Create();
        var hash = SecureToken.Hash(token);

        Assert.True(SecureToken.Matches(token, hash));
        Assert.False(SecureToken.Matches(SecureToken.Create(), hash));
        Assert.NotEqual(token, hash);
    }

    [Fact]
    public void Tokens_are_unique()
        => Assert.NotEqual(SecureToken.Create(), SecureToken.Create());

    [Fact]
    public void Password_policy_rejects_short_passwords()
        => Assert.False(PasswordPolicy.IsValid("short"));
}
