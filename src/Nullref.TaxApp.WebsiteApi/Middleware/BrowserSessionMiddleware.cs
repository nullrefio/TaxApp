using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Services;

namespace Nullref.TaxApp.WebsiteApi.Middleware;

/// <summary>
/// Copies the <c>X-Browser-Session</c> header onto the request's <see cref="IBrowserSessionContext"/>, the same way
/// <see cref="UserContextMiddleware"/> does for the signed-in account. It never rejects a request: a missing or wrong token simply
/// matches no session, and the service answers 404.
/// </summary>
public sealed class BrowserSessionMiddleware
{
    public const string HeaderName = "X-Browser-Session";

    /// <summary>Tokens are 43 characters; anything much longer is not one and is ignored.</summary>
    private const int MaxTokenLength = 200;

    private readonly RequestDelegate _next;

    public BrowserSessionMiddleware(RequestDelegate next)
    {
        _next = next.ThrowIfArgumentNull();
    }

    public async Task Invoke(HttpContext context, IBrowserSessionContext sessionContext)
    {
        var value = context.Request.Headers[HeaderName].ToString();
        if (!string.IsNullOrWhiteSpace(value) && value.Length <= MaxTokenLength)
            sessionContext.Token = value.Trim();

        await _next(context);
    }
}

public static class BrowserSessionMiddlewareExtensions
{
    public static IApplicationBuilder UseBrowserSession(this IApplicationBuilder app)
        => app.UseMiddleware<BrowserSessionMiddleware>();
}
