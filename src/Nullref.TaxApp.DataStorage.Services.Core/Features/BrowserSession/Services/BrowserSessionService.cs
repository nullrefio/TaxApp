using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Utilities;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Services;
using Nullref.TaxApp.Forms.W2Import;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Services;

public interface IBrowserSessionService
{
    /// <summary>Starts a session for a visitor with no account. Anonymous.</summary>
    [CommandMethod]
    Task<BrowserSessionStartedModel> Create();

    /// <summary>What the session holds. A missing, expired or someone else's session is a 404, and the website starts a new one.</summary>
    [QueryMethod]
    Task<BrowserSessionModel> Get();

    [CommandMethod]
    Task<BrowserSessionAnswersModel> UpdateAnswers(BrowserSessionAnswersModel model);

    /// <summary>Reads a W-2 PDF for the replica page. Nothing is saved and the Social Security number is dropped.</summary>
    [QueryMethod]
    Task<ParsedW2> ReadW2(W2UploadModel upload);

    /// <summary>Saves a W-2 the visitor has checked. Up to <see cref="BrowserSessionService.MaxW2PerSession"/> per session.</summary>
    [CommandMethod]
    Task<BrowserSessionW2Model> CreateW2(BrowserSessionW2CreateModel model);

    [CommandMethod]
    Task DeleteW2(Guid browserSessionW2Id);

    /// <summary>Ties the session to the signed-in account. Safe to repeat for the same account.</summary>
    [CommandMethod]
    Task<BrowserSessionModel> Claim();
}

/// <summary>
/// What a visitor does before they have an account. The browser holds a random token (the database keeps only its hash). Once an
/// account claims the session, only that account can read it and nothing in it can be changed. No uploaded file is ever stored.
/// </summary>
[ScopedLifetime]
public sealed class BrowserSessionService : ServiceBase, IBrowserSessionService
{
    public const int MaxW2PerSession = 4;

    /// <summary>The session stays alive this long after it was last used.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    private readonly IBrowserSessionContext _sessionContext;
    private readonly IW2ImportService _w2Import;

    public BrowserSessionService(
        IServiceConfiguration serviceConfiguration,
        IBrowserSessionContext sessionContext,
        IW2ImportService w2Import)
        : base(serviceConfiguration)
    {
        _sessionContext = sessionContext.ThrowIfArgumentNull();
        _w2Import = w2Import.ThrowIfArgumentNull();
    }

    public async Task<BrowserSessionStartedModel> Create()
    {
        var now = _dateService.CurrentDate;
        var token = SecureToken.Create();

        _context.BrowserSession.Add(new DbEntity.BrowserSession
        {
            TokenHash = SecureToken.Hash(token),
            LastSeenTimestamp = now,
            ExpiresTimestamp = now + Lifetime,
        });
        await _context.SaveChangesAsync();

        return new BrowserSessionStartedModel { Token = token, ExpiresTimestamp = (now + Lifetime).ToLocalDateTime() };
    }

    public async Task<BrowserSessionModel> Get()
    {
        var session = await Resolve(track: false);
        var w2s = await _context.BrowserSessionW2.AsNoTracking()
            .Where(x => x.BrowserSessionId == session.Id)
            .OrderBy(x => x.CreatedTimestamp)
            .ToListAsync();
        return session.ToModel(w2s);
    }

    public async Task<BrowserSessionAnswersModel> UpdateAnswers(BrowserSessionAnswersModel model)
    {
        model.Validate();
        if (model.YesNo.Count > DbEntity.BrowserSessionAnswers.MaxLengthValues.MaxYesNoKeys
            || model.YesNo.Keys.Any(k => string.IsNullOrWhiteSpace(k) || k.Length > DbEntity.BrowserSessionAnswers.MaxLengthValues.YesNo))
            ModelErrorCollection.ThrowError("Those answers are not valid.");

        var session = await Resolve(track: true);
        ThrowIfClaimed(session);

        session.Answers = new DbEntity.BrowserSessionAnswers
        {
            YesNo = new Dictionary<string, bool>(model.YesNo),
            JobCount = model.JobCount,
        };
        Touch(session);
        await _context.SaveChangesAsync();
        return session.Answers.ToModel();
    }

    public async Task<ParsedW2> ReadW2(W2UploadModel upload)
    {
        // Needs a live session so the endpoint cannot be used as an anonymous PDF parser.
        await Resolve(track: false);
        return await _w2Import.Parse(upload);
    }

    public async Task<BrowserSessionW2Model> CreateW2(BrowserSessionW2CreateModel model)
    {
        model.Validate();
        var session = await Resolve(track: true);
        ThrowIfClaimed(session);

        var count = await _context.BrowserSessionW2.CountAsync(x => x.BrowserSessionId == session.Id);
        if (count >= MaxW2PerSession)
            ModelErrorCollection.ThrowError($"You can add up to {MaxW2PerSession} W-2 forms here.");

        var row = new DbEntity.BrowserSessionW2 { BrowserSessionId = session.Id, Parsed = model.ToEntity() };
        _context.BrowserSessionW2.Add(row);
        Touch(session);
        await _context.SaveChangesAsync();
        return row.ToModel();
    }

    public async Task DeleteW2(Guid browserSessionW2Id)
    {
        var session = await Resolve(track: true);
        ThrowIfClaimed(session);

        var row = await _context.BrowserSessionW2
            .FirstOrDefaultAsync(x => x.Id == browserSessionW2Id && x.BrowserSessionId == session.Id)
            .ThrowIfNotFoundAsync(nameof(_context.BrowserSessionW2));
        _context.BrowserSessionW2.Remove(row);
        await _context.SaveChangesAsync();
    }

    public async Task<BrowserSessionModel> Claim()
    {
        var accountId = _userContextService.UserId;
        if (accountId == Guid.Empty)
            throw new UnauthorizedException();

        var session = await Resolve(track: true);
        if (session.UserAccountId is null)
        {
            session.UserAccountId = accountId;
            session.ClaimedTimestamp = _dateService.CurrentDate;
            await _context.SaveChangesAsync();
        }

        var w2s = await _context.BrowserSessionW2.AsNoTracking()
            .Where(x => x.BrowserSessionId == session.Id)
            .OrderBy(x => x.CreatedTimestamp)
            .ToListAsync();
        return session.ToModel(w2s);
    }

    /// <summary>
    /// Finds the caller's live session. Not found covers a missing header, an unknown token, an expired session and a session another
    /// account has claimed, so nobody learns which of those it was.
    /// </summary>
    private async Task<DbEntity.BrowserSession> Resolve(bool track)
    {
        var token = _sessionContext.Token;
        if (string.IsNullOrWhiteSpace(token))
            throw new EntityNotFoundException(nameof(_context.BrowserSession));

        var hash = SecureToken.Hash(token);
        var now = _dateService.CurrentDate;
        var query = track ? _context.BrowserSession : _context.BrowserSession.AsNoTracking();
        var session = await query
            .FirstOrDefaultAsync(x => x.TokenHash == hash && x.ExpiresTimestamp > now)
            .ThrowIfNotFoundAsync(nameof(_context.BrowserSession));

        if (session.UserAccountId is not null && session.UserAccountId != _userContextService.UserId)
            throw new EntityNotFoundException(nameof(_context.BrowserSession));

        return session;
    }

    private void Touch(DbEntity.BrowserSession session)
    {
        var now = _dateService.CurrentDate;
        session.LastSeenTimestamp = now;
        session.ExpiresTimestamp = now + Lifetime;
    }

    private static void ThrowIfClaimed(DbEntity.BrowserSession session)
    {
        if (session.UserAccountId is not null)
            ModelErrorCollection.ThrowError("This was already saved to your account.");
    }
}
