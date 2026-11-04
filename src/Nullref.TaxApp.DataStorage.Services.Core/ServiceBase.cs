using Microsoft.Extensions.Logging;
using Nullref.Common.ModelBases.Exceptions;

namespace Nullref.TaxApp.DataStorage.Services.Core;

public interface IServiceConfiguration
{
    DataContext Context { get; }
    ILoggerFactory LoggerFactory { get; }
    IUserContextService UserContextService { get; }
    ICacheProvider LocalCache { get; }
    IDateService DateService { get; }

    /// <summary>Encrypts and decrypts SSNs and bank numbers at rest. Registered as a singleton by the API host.</summary>
    ISecretProtector SecretProtector { get; }
}

[ScopedLifetime]
public class ServiceConfiguration : IServiceConfiguration
{
    internal readonly DataContext _context;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IUserContextService _userContextService;
    private readonly ICacheProvider _localCache;
    private readonly IDateService _dateService;
    private readonly ISecretProtector _secretProtector;

    public ServiceConfiguration(
        DataContext context,
        ILoggerFactory loggerFactory,
        IUserContextService userContextService,
        ICacheProvider localCache,
        IDateService dateService,
        ISecretProtector secretProtector)
    {
        _context = context;
        _loggerFactory = loggerFactory;
        _userContextService = userContextService;
        _localCache = localCache;
        _dateService = dateService;
        _secretProtector = secretProtector;
    }

    public DataContext Context => _context;
    public IUserContextService UserContextService => _userContextService;
    public ICacheProvider LocalCache => _localCache;
    public IDateService DateService => _dateService;
    public ISecretProtector SecretProtector => _secretProtector;
    public ILoggerFactory LoggerFactory => _loggerFactory;
}

/// <summary>
/// The base every feature service derives from.
/// </summary>
/// <remarks>
/// The calling account is <c>_userContextService.UserId</c> — a <see cref="Guid"/> that is a
/// <c>UserAccount.Id</c>. <c>UserContextMiddleware</c> puts it there once per request from the
/// validated bearer token, which is why a service can trust it without the controller passing
/// anything. Never take the caller as a method argument: every authorization check in this layer
/// depends on it being right, and a parameter is a place for a call site to get it wrong. An
/// anonymous request leaves it at <see cref="Guid.Empty"/>, which matches no account row — routes
/// that need a caller are gated by <c>[Authorize]</c>.
/// <para>
/// A return belongs to exactly one account: every query for a return, filer, dependent, W-2 or
/// calculation filters through <c>TaxReturn.UserAccountId == _userContextService.UserId</c>, and a
/// row owned by someone else is reported as not found, never as forbidden.
/// </para>
/// </remarks>
public abstract class ServiceBase : DatabaseService
{
    protected readonly IServiceConfiguration _serviceConfiguration;
    protected ICacheProvider _localCache => _serviceConfiguration.LocalCache;

    /// <summary>The clock. Services read the current time from here, never from <c>DateTime.UtcNow</c> (standards.md §12), so a test can pin it.</summary>
    protected IDateService _dateService => _serviceConfiguration.DateService;

    protected ISecretProtector _secretProtector => _serviceConfiguration.SecretProtector;

    protected ServiceBase(IServiceConfiguration serviceConfiguration)
        : base(serviceConfiguration.Context, serviceConfiguration.LoggerFactory, serviceConfiguration.UserContextService)
    {
        _serviceConfiguration = serviceConfiguration.ThrowIfArgumentNull();
    }
}

public abstract class DatabaseService : LoggerContainer
{
    protected readonly IUserContextService _userContextService;
    protected readonly DataContext _context;
    private readonly DisposableCollector _collector = new();

    protected DatabaseService(DataContext context, ILoggerFactory loggerFactory, IUserContextService userContextService)
        : base(loggerFactory)
    {
        _context = context.ThrowIfArgumentNull();
        _userContextService = userContextService.ThrowIfArgumentNull();
        _collector.Add(_logger.WithScope(new
        {
            userContextService.ScopeId,
            userContextService.TrackingId,
        }));
    }

    public IUserContextService UserContextService => _userContextService;

    /// <summary>
    /// The calling account row. Checked against the database rather than trusted from the token, so a
    /// deleted account stops working immediately instead of when its bearer token expires.
    /// </summary>
    protected async Task<DbEntity.UserAccount> GetCallerAccount()
    {
        var account = await _context.UserAccount
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == _userContextService.UserId);

        return account ?? throw new UnauthorizedException();
    }

    protected override void Dispose(bool disposing)
    {
        (_collector as IDisposable).Dispose();
        base.Dispose(disposing);
    }
}

/// <remarks>
/// Deliberately <b>not</b> <c>[ScopedLifetime]</c>. The API registers it by hand, once, and
/// forwards <c>IUserContextService</c> to that same instance (standards.md §13). An attribute here
/// would make <c>InstallServicesAllAssemblies</c> register it a second time, so the middleware
/// would write the caller onto one object and every service would read an empty id off another.
/// </remarks>
public class UserContextModel : BaseUserContextService
{
    public override bool HasUserValue => UserId != Guid.Empty;
}

public class ConfigHelper
{
    public static string SiteName => "Nullref TaxApp";
}
