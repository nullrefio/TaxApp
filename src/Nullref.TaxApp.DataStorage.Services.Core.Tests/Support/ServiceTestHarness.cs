using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Nullref.Common.Caching;
using Nullref.Common.ModelBases;
using Nullref.EFCore.Extensions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Services;
using Nullref.TaxApp.Infrastructure.Security;

namespace Nullref.TaxApp.DataStorage.Services.Core.Tests.Support;

internal sealed class NoSecrets : ISecretProtector
{
    public string Protect(string plainText) => plainText;
    public string Unprotect(string protectedValue) => protectedValue;
}

/// <summary>
/// A real <see cref="DataContext"/> on an in-memory database with the services around it wired by hand, so a feature service
/// can be tested without Postgres. Each harness gets its own empty database.
/// </summary>
internal sealed class ServiceTestHarness : IDisposable
{
    private readonly string _databaseName = Guid.NewGuid().ToString();
    private readonly LazyCache.CachingService _cache = new();

    public ServiceTestHarness()
    {
        Clock = new DateService(() => _now);
        User = new UserContextModel();
        SessionContext = new BrowserSessionContext();
    }

    private DateTime _now = new(2026, 11, 5, 12, 0, 0, DateTimeKind.Utc);

    public DateService Clock { get; }

    /// <summary>Moves the clock forward.</summary>
    public void Advance(TimeSpan by) => _now += by;
    public UserContextModel User { get; }
    public BrowserSessionContext SessionContext { get; }

    /// <summary>A fresh context on the same database, like a new request.</summary>
    public DataContext NewContext()
    {
        var options = new DbContextOptionsBuilder<DataContext>().UseInMemoryDatabase(_databaseName).Options;
        return new DataContext(new ContextStartup(null), options);
    }

    public IServiceConfiguration Configuration(DataContext context) =>
        new ServiceConfiguration(context, NullLoggerFactory.Instance, User, new MemoryCacheProvider(_cache), Clock, new NoSecrets());

    public void Dispose() { }
}
