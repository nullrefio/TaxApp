using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Models;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Utilities;

public static class Extensions
{
    public static AccountModel ToModel(this DbEntity.UserAccount item)
        => new()
        {
            AccountId = item.Id,
            Email = item.Email,
            IsEmailVerified = item.IsEmailVerified,
        };

    /// <summary>Emails compare case-insensitively and without surrounding spaces.</summary>
    public static string NormalizeEmail(this string email) => email.Trim().ToLowerInvariant();
}
