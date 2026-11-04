using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Services;

public interface ITokenService
{
    TokenModel Create(DbEntity.UserAccount account);
}

/// <summary>Mints the local bearer token. The API validates it with the same issuer, audience and signing key (Startup).</summary>
[ScopedLifetime]
public class TokenService : ITokenService
{
    public const string AccountRole = "Account";

    private readonly JwtSettings _settings;
    private readonly IDateService _dateService;

    public TokenService(JwtSettings settings, IDateService dateService)
    {
        _settings = settings.ThrowIfArgumentNull();
        _dateService = dateService.ThrowIfArgumentNull();
    }

    public TokenModel Create(DbEntity.UserAccount account)
    {
        var now = _dateService.CurrentDate;
        var expires = now.AddDays(_settings.ExpirationDays);

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.RequireSigningKey())),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims:
            [
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Role, AccountRole),
            ],
            notBefore: now,
            expires: expires,
            signingCredentials: credentials);

        return new TokenModel
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresTimestamp = expires,
            Account = account.ToModel(),
        };
    }
}
