namespace Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Services;

/// <summary>
/// The browser-session token of the current request, put there by the API's middleware from the <c>X-Browser-Session</c> header.
/// Like <see cref="IUserContextService"/>, services read it from here rather than taking it as an argument.
/// </summary>
public interface IBrowserSessionContext
{
    string? Token { get; set; }
}

[ScopedLifetime]
public class BrowserSessionContext : IBrowserSessionContext
{
    public string? Token { get; set; }
}
