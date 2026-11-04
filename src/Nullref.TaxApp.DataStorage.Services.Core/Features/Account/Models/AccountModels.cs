using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Models;

/// <summary>Sign-up. The password is checked against <see cref="PasswordPolicy"/> by the service.</summary>
public class CreateAccountModel : AbstractValidatableModel, IModel
{
    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.UserAccount.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(PasswordPolicy.MaxLength)]
    public string Password { get; set; } = string.Empty;
}

public class LoginModel : AbstractValidatableModel, IModel
{
    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.UserAccount.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(PasswordPolicy.MaxLength)]
    public string Password { get; set; } = string.Empty;
}

/// <summary>Deleting an account removes every return it owns, so the password is asked for again.</summary>
public class DeleteAccountModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(PasswordPolicy.MaxLength)]
    public string Password { get; set; } = string.Empty;
}

public class PasswordResetRequestModel : AbstractValidatableModel, IModel
{
    [Required]
    [EmailAddress]
    [MaxLength(DbEntity.UserAccount.MaxLengthValues.Email)]
    [AutoTrim]
    public string Email { get; set; } = string.Empty;
}

public class PasswordResetModel : AbstractValidatableModel, IModel
{
    [Required]
    [MaxLength(200)]
    [AutoTrim]
    public string Token { get; set; } = string.Empty;

    [Required]
    [MaxLength(PasswordPolicy.MaxLength)]
    public string NewPassword { get; set; } = string.Empty;
}

[ReadOnly(true)]
public class AccountModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid AccountId { get; internal set; }

    [Required]
    [MaxLength(DbEntity.UserAccount.MaxLengthValues.Email)]
    public string Email { get; internal set; } = string.Empty;

    [Required]
    public bool IsEmailVerified { get; internal set; }

    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public override string ToString() => Email;
}

/// <summary>The bearer token a sign-in or sign-up returns.</summary>
[ReadOnly(true)]
public class TokenModel : AbstractValidatableModel, IModel
{
    [Required]
    public string AccessToken { get; internal set; } = string.Empty;

    [Required]
    public DateTime ExpiresTimestamp { get; internal set; }

    [Required]
    public AccountModel Account { get; internal set; } = new();
}
