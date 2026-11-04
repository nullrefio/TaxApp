using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxYear.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxYear.Queries;
using Swashbuckle.AspNetCore.Annotations;

namespace Nullref.TaxApp.WebsiteApi.Controllers;

/// <summary>The headline figures for a tax year.</summary>
[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[AllowAnonymous]
public class TaxYearController(IMediator mediator) : AppControllerBase(mediator)
{
    internal const string ControllerMainPath = "tax-year";

    [SwaggerOperation(Summary = "Gets a tax year's headline figures")]
    [HttpGet("{taxYear:int}")]
    public async Task<ActionResult<TaxYearModel>> GetTaxYear([FromRoute][Required] int taxYear)
        => Ok(await _mediator.Send(new GetTaxYearQuery(taxYear)));
}
