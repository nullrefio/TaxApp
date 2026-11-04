using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.PasswordReset.Services;

public interface IPasswordResetService
{
    /// <summary>Always completes the same way whether or not the email has an account, so the endpoint cannot be used to find out who is registered.</summary>
    [CommandMethod]
    Task Create(PasswordResetRequestModel model);

    [CommandMethod]
    Task Update(PasswordResetModel model);
}

[ScopedLifetime]
public class PasswordResetService : ServiceBase, IPasswordResetService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(1);

    private readonly IAccountMailer _mailer;

    public PasswordResetService(IServiceConfiguration serviceConfiguration, IAccountMailer mailer)
        : base(serviceConfiguration)
    {
        _mailer = mailer.ThrowIfArgumentNull();
    }

    public async Task Create(PasswordResetRequestModel model)
    {
        model.Validate();

        var email = model.Email.NormalizeEmail();
        var account = await _context.UserAccount.AsNoTracking().FirstOrDefaultAsync(x => x.Email == email);
        if (account is null) return;

        var now = _dateService.CurrentDate;

        // Older unused reset tokens stop working once a new one is issued.
        var stale = await _context.AccountToken
            .Where(x => x.UserAccountId == account.Id && x.Kind == AccountTokenKindConstants.PasswordReset && x.UsedTimestamp == null)
            .ToListAsync();
        foreach (var old in stale) old.UsedTimestamp = now;

        var raw = SecureToken.Create();
        _context.AccountToken.Add(new DbEntity.AccountToken
        {
            UserAccountId = account.Id,
            Kind = AccountTokenKindConstants.PasswordReset,
            TokenHash = SecureToken.Hash(raw),
            ExpiresTimestamp = now.Add(TokenLifetime),
        });
        await _context.SaveChangesAsync();

        await _mailer.SendPasswordReset(account.Email, raw);
    }

    public async Task Update(PasswordResetModel model)
    {
        model.Validate();
        AccountService.ThrowIfWeakPassword(model.NewPassword);

        var now = _dateService.CurrentDate;
        var hash = SecureToken.Hash(model.Token);

        var token = await _context.AccountToken
            .Include(x => x.UserAccount)
            .FirstOrDefaultAsync(x => x.TokenHash == hash && x.Kind == AccountTokenKindConstants.PasswordReset);

        if (token is null || token.UsedTimestamp is not null || token.ExpiresTimestamp < now)
            new InvalidTokenException("The password reset token is invalid or expired.");

        token.UsedTimestamp = now;
        token.UserAccount.PasswordHash = PasswordHasher.Hash(model.NewPassword);

        await _context.SaveChangesAsync();
    }
}
