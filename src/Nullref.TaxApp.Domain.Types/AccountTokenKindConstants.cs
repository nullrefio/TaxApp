namespace Nullref.TaxApp.Domain.Types;

public enum AccountTokenKindConstants
{
    Unknown = 0,

    [Display(Name = "Password reset")]
    [Description("A single-use link that lets the account owner choose a new password")]
    PasswordReset = 1,

    [Display(Name = "Email verification")]
    [Description("A single-use link that proves the account owner controls the email address")]
    EmailVerification = 2,
}
