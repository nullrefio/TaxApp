using Microsoft.Extensions.Logging;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Services;

/// <summary>Sends the account emails. No provider is chosen yet (open question in the plan), so the shipped implementation only logs that a send was requested.</summary>
public interface IAccountMailer
{
    Task SendPasswordReset(string email, string rawToken);
}

/// <summary>
/// Placeholder: it never logs the token or the address, because either would defeat the point of a
/// reset link. Replace it with a real sender before launch; until then password reset cannot complete
/// outside of tests.
/// </summary>
[ScopedLifetime]
public class LoggingAccountMailer : IAccountMailer
{
    private readonly ILogger<LoggingAccountMailer> _logger;

    public LoggingAccountMailer(ILogger<LoggingAccountMailer> logger)
    {
        _logger = logger;
    }

    public Task SendPasswordReset(string email, string rawToken)
    {
        _logger.LogWarning("A password reset email was requested but no mail provider is configured; nothing was sent.");
        return Task.CompletedTask;
    }
}
