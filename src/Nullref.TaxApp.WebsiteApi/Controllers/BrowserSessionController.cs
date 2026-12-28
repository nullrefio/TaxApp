using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Queries;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Services;
using Nullref.TaxApp.Forms.W2Import;
using Nullref.TaxApp.WebsiteApi.ServiceInstallers;
using Swashbuckle.AspNetCore.Annotations;

namespace Nullref.TaxApp.WebsiteApi.Controllers;

/// <summary>
/// What a visitor does before they have an account. The browser sends its token in the <c>X-Browser-Session</c> header. Once the
/// visitor signs up or in, <c>claim</c> ties the session to the account.
/// </summary>
[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[SwaggerTag("Browser session API: what a visitor does before they have an account")]
public class BrowserSessionController : AppControllerBase
{
    public BrowserSessionController(IMediator mediator)
        : base(mediator)
    {
    }

    internal const string ControllerMainPath = "browser-session";
    internal const string AnswersPath = "answers";
    internal const string W2Path = "w2";
    internal const string W2ReadPath = "w2/read";
    internal const string ClaimPath = "claim";

    [SwaggerOperation(Summary = "Starts a session for a visitor. The token in the answer is shown only once")]
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.SessionCreatePolicy)]
    public async Task<ActionResult<BrowserSessionStartedModel>> Create()
        => Ok(await _mediator.Send(new CreateBrowserSessionCommand()));

    [SwaggerOperation(Summary = "Gets the answers and W-2 values saved in the session")]
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<BrowserSessionModel>> Get()
        => Ok(await _mediator.Send(new GetBrowserSessionQuery()));

    [SwaggerOperation(Summary = "Saves the answers to the can-we-do-your-taxes questions")]
    [HttpPut(AnswersPath)]
    [AllowAnonymous]
    public async Task<ActionResult<BrowserSessionAnswersModel>> UpdateAnswers([FromBody, Required] BrowserSessionAnswersModel model)
        => Ok(await _mediator.Send(new UpdateAnswersBrowserSessionCommand(model)));

    [SwaggerOperation(Summary = "Reads a W-2 PDF and returns what it says, without the Social Security number. Nothing is stored")]
    [HttpPost(W2ReadPath)]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.SessionUploadPolicy)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(W2ImportService.MaxUploadBytes + 100_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = W2ImportService.MaxUploadBytes + 100_000)]
    public async Task<ActionResult<ParsedW2>> UploadW2(IFormFile file)
    {
        if (file.Length > W2ImportService.MaxUploadBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge);

        await using var stream = file.OpenReadStream();
        using var memory = new MemoryStream((int)file.Length);
        await stream.CopyToAsync(memory);

        Response.Headers.CacheControl = "no-store";
        return Ok(await _mediator.Send(new ReadW2BrowserSessionQuery(new W2UploadModel { Content = memory.ToArray() })));
    }

    [SwaggerOperation(Summary = "Saves a W-2 the visitor has checked. It never contains a Social Security number")]
    [HttpPost(W2Path)]
    [AllowAnonymous]
    public async Task<ActionResult<BrowserSessionW2Model>> CreateW2([FromBody, Required] BrowserSessionW2CreateModel model)
        => Ok(await _mediator.Send(new CreateW2BrowserSessionCommand(model)));

    [SwaggerOperation(Summary = "Removes a saved W-2")]
    [HttpDelete($"{W2Path}/{{{nameof(browserSessionW2Id)}:guid}}")]
    [AllowAnonymous]
    public async Task<ActionResult> DeleteW2([FromRoute, Required] Guid browserSessionW2Id)
    {
        await _mediator.Send(new DeleteW2BrowserSessionCommand(browserSessionW2Id));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Ties the session to the signed-in account")]
    [HttpPost(ClaimPath)]
    [Authorize(Roles = TokenService.AccountRole)]
    public async Task<ActionResult<BrowserSessionModel>> ExecuteClaim()
        => Ok(await _mediator.Send(new ClaimBrowserSessionCommand()));
}
