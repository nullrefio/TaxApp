using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Queries;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Services;
using Nullref.TaxApp.Forms.W2Import;
using Swashbuckle.AspNetCore.Annotations;

namespace Nullref.TaxApp.WebsiteApi.Controllers;

/// <summary>Reads an uploaded W-2 PDF so a return can be started from it.</summary>
[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[Authorize(Roles = TokenService.AccountRole)]
public class W2ImportController(IMediator mediator) : AppControllerBase(mediator)
{
    internal const string ControllerMainPath = "w2-import";

    [SwaggerOperation(Summary = "Reads a W-2 PDF and returns what it says. Nothing is stored")]
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(W2ImportService.MaxUploadBytes + 100_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = W2ImportService.MaxUploadBytes + 100_000)]
    public async Task<ActionResult<ParsedW2>> UploadParse(IFormFile file)
    {
        if (file.Length > W2ImportService.MaxUploadBytes)
            return StatusCode(StatusCodes.Status413PayloadTooLarge);

        await using var stream = file.OpenReadStream();
        using var memory = new MemoryStream((int)file.Length);
        await stream.CopyToAsync(memory);

        Response.Headers.CacheControl = "no-store";
        return Ok(await _mediator.Send(new ParseW2ImportQuery(new W2UploadModel { Content = memory.ToArray() })));
    }
}
