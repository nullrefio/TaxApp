using Microsoft.AspNetCore.Http;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Services;
using Nullref.TaxApp.WebsiteApi.Middleware;
using Xunit;

namespace Nullref.TaxApp.WebsiteApi.ValidatorTests;

public class BrowserSessionMiddlewareTests
{
    private static async Task<(string? Token, bool NextCalled)> Run(string? header)
    {
        var context = new DefaultHttpContext();
        if (header is not null)
            context.Request.Headers[BrowserSessionMiddleware.HeaderName] = header;
        var sessionContext = new BrowserSessionContext();
        var nextCalled = false;
        var middleware = new BrowserSessionMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        });

        await middleware.Invoke(context, sessionContext);

        return (sessionContext.Token, nextCalled);
    }

    [Fact]
    public async Task Invoke_WithHeader_PutsTrimmedTokenOnTheContext()
    {
        var (token, nextCalled) = await Run("  abc123  ");

        Assert.Equal("abc123", token);
        Assert.True(nextCalled);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Invoke_WithoutUsableHeader_LeavesTokenEmptyAndContinues(string? header)
    {
        var (token, nextCalled) = await Run(header);

        Assert.Null(token);
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task Invoke_WithAbsurdlyLongHeader_IgnoresItAndContinues()
    {
        var (token, nextCalled) = await Run(new string('x', 201));

        Assert.Null(token);
        Assert.True(nextCalled);
    }

    [Fact]
    public void HeaderName_IsTheOneTheWebsiteSends()
    {
        Assert.Equal("X-Browser-Session", BrowserSessionMiddleware.HeaderName);
    }
}
