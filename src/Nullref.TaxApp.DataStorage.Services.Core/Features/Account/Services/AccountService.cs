using Microsoft.Extensions.Logging;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Utilities;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Services;

public interface IAccountService
{
    [CommandMethod]
    Task<TokenModel> Create(CreateAccountModel model);

    [CommandMethod]
    Task<TokenModel> CreateToken(LoginModel model);

    [QueryMethod]
    Task<AccountModel> Get();

    [CommandMethod]
    Task Delete(DeleteAccountModel model);
}

/// <summary>
/// Sign-up, sign-in and account deletion. Deleting removes every return the account owns, child rows first,
/// in one SaveChanges (ContextBase forces Restrict on every foreign key, so there is no database cascade).
/// </summary>
[ScopedLifetime]
public class AccountService : ServiceBase, IAccountService
{
    // A hash to verify against when the email is unknown, so a missing account costs the same time as a wrong password.
    private static readonly string DummyHash = PasswordHasher.Hash("not-a-real-password");

    private readonly ITokenService _tokenService;

    public AccountService(IServiceConfiguration serviceConfiguration, ITokenService tokenService)
        : base(serviceConfiguration)
    {
        _tokenService = tokenService.ThrowIfArgumentNull();
    }

    public async Task<TokenModel> Create(CreateAccountModel model)
    {
        model.Validate();
        ThrowIfWeakPassword(model.Password);

        var email = model.Email.NormalizeEmail();
        if (await _context.UserAccount.AsNoTracking().AnyAsync(x => x.Email == email))
            throw new EntityExistsException("An account with that email address already exists.");

        var account = new DbEntity.UserAccount
        {
            Email = email,
            PasswordHash = PasswordHasher.Hash(model.Password),
            LastLoginTimestamp = _dateService.CurrentDate,
        };

        _context.UserAccount.Add(account);
        await _context.SaveChangesAsync();

        return _tokenService.Create(account);
    }

    public async Task<TokenModel> CreateToken(LoginModel model)
    {
        model.Validate();

        var email = model.Email.NormalizeEmail();
        var account = await _context.UserAccount.FirstOrDefaultAsync(x => x.Email == email);

        var verified = PasswordHasher.Verify(model.Password, account?.PasswordHash ?? DummyHash);
        if (account is null || !verified)
            throw new UnauthorizedException();

        account.LastLoginTimestamp = _dateService.CurrentDate;
        await _context.SaveChangesAsync();

        return _tokenService.Create(account);
    }

    public async Task<AccountModel> Get()
    {
        var accountId = _userContextService.UserId;
        var account = await _context.UserAccount
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == accountId);

        return account is null ? throw new UnauthorizedException() : account.ToModel();
    }

    public async Task Delete(DeleteAccountModel model)
    {
        model.Validate();

        var accountId = _userContextService.UserId;
        var account = await _context.UserAccount.FirstOrDefaultAsync(x => x.Id == accountId)
                      ?? throw new UnauthorizedException();

        if (!PasswordHasher.Verify(model.Password, account.PasswordHash))
            throw new ForbiddenException();

        var returns = await _context.TaxReturn
            .Where(x => x.UserAccountId == accountId)
            .WithDeletionIncludes()
            .ToListAsync();
        _context.RemoveReturnTrees(returns);

        var sessionIds = await _context.BrowserSession.Where(x => x.UserAccountId == accountId).Select(x => x.Id).ToListAsync();
        _context.BrowserSessionW2.RemoveRange(await _context.BrowserSessionW2.Where(x => sessionIds.Contains(x.BrowserSessionId)).ToListAsync());
        _context.BrowserSession.RemoveRange(await _context.BrowserSession.Where(x => x.UserAccountId == accountId).ToListAsync());

        _context.AccountToken.RemoveRange(await _context.AccountToken.Where(x => x.UserAccountId == accountId).ToListAsync());
        _context.UserAccount.Remove(account);

        await _context.SaveChangesAsync();
    }

    internal static void ThrowIfWeakPassword(string password)
    {
        var problems = PasswordPolicy.Check(password);
        if (problems.Count > 0)
            ModelErrorCollection.ThrowError(problems[0]);
    }
}
