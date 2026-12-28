using System.Reflection;
using System.Threading.RateLimiting;
using Nullref.Common.DependencyInjection;

namespace Nullref.TaxApp.WebsiteApi.ServiceInstallers;

public class RateLimiterInstaller : IServiceInstaller
{
    /// <summary>
    /// Named policy for the anonymous credential routes (register, login, password reset): per-IP
    /// fixed window, much tighter than the global limiter. Applied with <c>[EnableRateLimiting]</c>;
    /// it runs in addition to the global limiter, not instead of it.
    /// </summary>
    public const string AuthPolicy = "auth";

    /// <summary>Starting a browser session (anonymous): few per IP per hour.</summary>
    public const string SessionCreatePolicy = "session-create";

    /// <summary>Reading an uploaded W-2 before sign-up (anonymous, CPU heavy): capped per IP per hour.</summary>
    public const string SessionUploadPolicy = "session-upload";

    public void InstallServices(IServiceCollection services, IConfiguration configuration, Dictionary<string, string> bag, params Assembly[] assemblies)
        => InstallServices(services, configuration, assemblies);

    public void InstallServices(IServiceCollection services, IConfiguration configuration, params Assembly[] assemblies)
    {
        var settings = configuration.GetSection("RateLimiting").Get<RateLimiterSettings>() ?? new RateLimiterSettings();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.PermitLimit,
                        Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = settings.QueueLimit,
                    }));

            options.AddPolicy(AuthPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.AuthPermitLimit,
                        Window = TimeSpan.FromSeconds(settings.AuthWindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = settings.QueueLimit,
                    }));

            options.AddPolicy(SessionCreatePolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.SessionCreatePermitLimit,
                        Window = TimeSpan.FromHours(1),
                        QueueLimit = 0,
                    }));

            options.AddPolicy(SessionUploadPolicy, httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.SessionUploadPermitLimit,
                        Window = TimeSpan.FromHours(1),
                        QueueLimit = 0,
                    }));
        });
    }
}

public class RateLimiterSettings
{
    public int PermitLimit { get; set; } = 100;
    public int WindowSeconds { get; set; } = 60;
    public int QueueLimit { get; set; } = 0;

    /// <summary>Requests per IP per window on the anonymous credential routes (the named <c>auth</c> policy).</summary>
    public int AuthPermitLimit { get; set; } = 10;

    public int AuthWindowSeconds { get; set; } = 60;

    /// <summary>New browser sessions per IP per hour.</summary>
    public int SessionCreatePermitLimit { get; set; } = 20;

    /// <summary>W-2 uploads per IP per hour before an account exists.</summary>
    public int SessionUploadPermitLimit { get; set; } = 30;
}
