namespace Nullref.TaxApp.Infrastructure.Security;

/// <summary>
/// Password rules for sign-up and password reset. The plan sets no numbers, so these are starting values:
/// length only, no composition rules, in line with current NIST guidance. Change here, nowhere else.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    public static IReadOnlyList<string> Check(string? password)
    {
        var errors = new List<string>();

        if (string.IsNullOrEmpty(password))
        {
            errors.Add("Password is required.");
            return errors;
        }

        if (password.Length < MinLength) errors.Add($"Password must be at least {MinLength} characters.");
        if (password.Length > MaxLength) errors.Add($"Password must be at most {MaxLength} characters.");
        if (string.IsNullOrWhiteSpace(password)) errors.Add("Password cannot be only whitespace.");

        return errors;
    }

    public static bool IsValid(string? password) => Check(password).Count == 0;
}
