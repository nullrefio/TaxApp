using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Tests.Support;

namespace Nullref.TaxApp.DataStorage.Services.Core.Tests;

public class BrowserSessionServiceTests : IDisposable
{
    private readonly ServiceTestHarness _harness = new();

    public void Dispose() => _harness.Dispose();

    /// <summary>A service on a new context, like a new request that carries the given token.</summary>
    private BrowserSessionService Service(string? token = null, Guid? accountId = null)
    {
        _harness.SessionContext.Token = token;
        _harness.User.UserId = accountId ?? Guid.Empty;
        var context = _harness.NewContext();
        return new BrowserSessionService(_harness.Configuration(context), _harness.SessionContext, new NoW2Import());
    }

    private async Task<string> StartSession() => (await Service().Create()).Token;

    private static BrowserSessionW2CreateModel W2(string employer = "Acme") => new()
    {
        TaxYear = 2025,
        EmployeeFirstName = "Avery",
        EmployeeLastName = "Alvarez",
        EmployerName = employer,
        Box1Wages = 52000m,
    };

    [Fact]
    public async Task Create_ReturnsTokenAndKeepsOnlyItsHash()
    {
        // Act
        var started = await Service().Create();

        // Assert
        Assert.False(string.IsNullOrWhiteSpace(started.Token));
        var stored = Assert.Single(_harness.NewContext().BrowserSession.ToList());
        Assert.NotEqual(started.Token, stored.TokenHash);
        Assert.DoesNotContain(started.Token, stored.TokenHash, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Get_WithoutTokenOrWithUnknownToken_IsNotFound()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service(null).Get());
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service("not-a-real-token").Get());
    }

    [Fact]
    public async Task Get_AfterThirtyOneDays_IsNotFound()
    {
        // Arrange
        var token = await StartSession();
        _harness.Advance(TimeSpan.FromDays(31));

        // Act / Assert
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service(token).Get());
    }

    [Fact]
    public async Task CreateW2_ExtendsTheSessionFromTheLastUse()
    {
        // Arrange
        var token = await StartSession();
        _harness.Advance(TimeSpan.FromDays(20));
        await Service(token).CreateW2(W2());
        _harness.Advance(TimeSpan.FromDays(20));

        // Act: 40 days after the start, but only 20 after the last use
        var result = await Service(token).Get();

        // Assert
        Assert.Single(result.W2List);
    }

    [Fact]
    public async Task UpdateAnswers_SavesThemAndGetReturnsThem()
    {
        // Arrange
        var token = await StartSession();
        var answers = new BrowserSessionAnswersModel { YesNo = new() { ["hasW2"] = true }, JobCount = 2 };

        // Act
        await Service(token).UpdateAnswers(answers);
        var result = await Service(token).Get();

        // Assert
        Assert.True(result.Answers.YesNo["hasW2"]);
        Assert.Equal(2, result.Answers.JobCount);
    }

    [Fact]
    public async Task CreateW2_AtTheLimit_IsRefused()
    {
        // Arrange
        var token = await StartSession();
        for (var i = 0; i < BrowserSessionService.MaxW2PerSession; i++)
            await Service(token).CreateW2(W2($"Employer {i}"));

        // Act / Assert
        await Assert.ThrowsAnyAsync<Exception>(() => Service(token).CreateW2(W2("One too many")));
        Assert.Equal(BrowserSessionService.MaxW2PerSession, (await Service(token).Get()).W2List.Count);
    }

    [Fact]
    public async Task DeleteW2_RemovesOnlyThatW2()
    {
        // Arrange
        var token = await StartSession();
        var keep = await Service(token).CreateW2(W2("Keep"));
        var drop = await Service(token).CreateW2(W2("Drop"));

        // Act
        await Service(token).DeleteW2(drop.BrowserSessionW2Id);

        // Assert
        var left = Assert.Single((await Service(token).Get()).W2List);
        Assert.Equal(keep.BrowserSessionW2Id, left.BrowserSessionW2Id);
    }

    [Fact]
    public async Task DeleteW2_FromAnotherSession_IsNotFoundAndDeletesNothing()
    {
        // Arrange
        var mine = await StartSession();
        var theirs = await StartSession();
        var theirW2 = await Service(theirs).CreateW2(W2());

        // Act / Assert
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service(mine).DeleteW2(theirW2.BrowserSessionW2Id));
        Assert.Single((await Service(theirs).Get()).W2List);
    }

    [Fact]
    public async Task Claim_TiesTheSessionToTheAccountAndReturnsItsW2s()
    {
        // Arrange
        var token = await StartSession();
        await Service(token).CreateW2(W2());
        var account = Guid.NewGuid();

        // Act
        var claimed = await Service(token, account).Claim();

        // Assert
        Assert.Single(claimed.W2List);
        Assert.True(claimed.IsClaimed);
    }

    [Fact]
    public async Task Claim_WithoutSignIn_IsUnauthorized()
    {
        var token = await StartSession();

        await Assert.ThrowsAsync<UnauthorizedException>(() => Service(token, Guid.Empty).Claim());
    }

    [Fact]
    public async Task Claim_ByTheSameAccountAgain_Succeeds()
    {
        // Arrange
        var token = await StartSession();
        var account = Guid.NewGuid();
        await Service(token, account).Claim();

        // Act
        var again = await Service(token, account).Claim();

        // Assert
        Assert.True(again.IsClaimed);
    }

    [Fact]
    public async Task AfterClaim_AnotherAccountSeesNothing()
    {
        // Arrange
        var token = await StartSession();
        await Service(token, Guid.NewGuid()).Claim();

        // Act / Assert
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service(token, Guid.NewGuid()).Get());
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service(token, Guid.NewGuid()).Claim());
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service(token, Guid.Empty).Get());
    }

    [Fact]
    public async Task AfterClaim_TheSessionCannotBeChanged()
    {
        // Arrange
        var token = await StartSession();
        var account = Guid.NewGuid();
        var w2 = await Service(token).CreateW2(W2());
        await Service(token, account).Claim();

        // Act / Assert
        await Assert.ThrowsAnyAsync<Exception>(() => Service(token, account).CreateW2(W2("Late")));
        await Assert.ThrowsAnyAsync<Exception>(() => Service(token, account).DeleteW2(w2.BrowserSessionW2Id));
        await Assert.ThrowsAnyAsync<Exception>(() => Service(token, account).UpdateAnswers(new BrowserSessionAnswersModel()));
        Assert.Single((await Service(token, account).Get()).W2List);
    }

    [Fact]
    public async Task ReadW2_NeedsALiveSession()
    {
        await Assert.ThrowsAsync<EntityNotFoundException>(() => Service("nope").ReadW2(null!));
    }

    /// <summary>Stands in for the PDF reader; <c>ReadW2</c> only checks the session before it hands over.</summary>
    private sealed class NoW2Import : IW2ImportService
    {
        public Task<Nullref.TaxApp.Forms.W2Import.ParsedW2> Parse(W2UploadModel upload) =>
            throw new NotSupportedException();
    }
}
