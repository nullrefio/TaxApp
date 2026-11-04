using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Queries;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Dependent.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Eligibility.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Filer.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Form.Queries;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.IncomeDocument.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.W2.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Queries;
using Swashbuckle.AspNetCore.Annotations;

namespace Nullref.TaxApp.WebsiteApi.Controllers;

/// <summary>The signed-in account's returns and everything inside them.</summary>
[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[Authorize(Roles = TokenService.AccountRole)]
public class TaxReturnController(IMediator mediator) : AppControllerBase(mediator)
{
    internal const string ControllerMainPath = "tax-return";

    [SwaggerOperation(Summary = "Lists the account's returns")]
    [HttpGet]
    public async Task<ActionResult<ListItemsModel<TaxReturnListModel>>> GetTaxReturns()
        => Ok(await _mediator.Send(new GetTaxReturnQuery()));

    [SwaggerOperation(Summary = "Starts a return for a tax year")]
    [HttpPost]
    public async Task<ActionResult<TaxReturnModel>> Create([FromBody][Required] CreateTaxReturnModel model)
        => Ok(await _mediator.Send(new CreateTaxReturnCommand(model)));

    [SwaggerOperation(Summary = "Gets a return with its filers, dependents and W-2s")]
    [HttpGet("{taxReturnId:guid}")]
    public async Task<ActionResult<TaxReturnModel>> GetTaxReturn([FromRoute][Required] Guid taxReturnId)
        => Ok(await _mediator.Send(new FindTaxReturnQuery(taxReturnId)));

    [SwaggerOperation(Summary = "Sets filing status, charitable gifts, address and direct deposit")]
    [HttpPut("{taxReturnId:guid}")]
    public async Task<ActionResult<TaxReturnModel>> Update(
        [FromRoute][Required] Guid taxReturnId,
        [FromBody][Required] UpdateTaxReturnModel model)
        => Ok(await _mediator.Send(new UpdateTaxReturnCommand(taxReturnId, model)));

    [SwaggerOperation(Summary = "Deletes a return and everything in it")]
    [HttpDelete("{taxReturnId:guid}")]
    public async Task<ActionResult> Delete([FromRoute][Required] Guid taxReturnId)
    {
        await _mediator.Send(new DeleteTaxReturnCommand(taxReturnId));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Saves the eligibility answers and reports what stops the return")]
    [HttpPut("{taxReturnId:guid}/eligibility")]
    public async Task<ActionResult<EligibilityResultModel>> UpdateEligibility(
        [FromRoute][Required] Guid taxReturnId,
        [FromBody][Required] EligibilityAnswersModel model)
        => Ok(await _mediator.Send(new UpdateEligibilityCommand(taxReturnId, model)));

    [SwaggerOperation(Summary = "Replaces the return's filers")]
    [HttpPut("{taxReturnId:guid}/filer")]
    public async Task<ActionResult<ListItemsModel<FilerModel>>> UpdateFiler(
        [FromRoute][Required] Guid taxReturnId,
        [FromBody][Required] UpdateFilersModel model)
        => Ok(await _mediator.Send(new UpdateFilerCommand(taxReturnId, model)));

    [SwaggerOperation(Summary = "Adds a dependent")]
    [HttpPost("{taxReturnId:guid}/dependent")]
    public async Task<ActionResult<DependentModel>> CreateDependent(
        [FromRoute][Required] Guid taxReturnId,
        [FromBody][Required] DependentWriteModel model)
        => Ok(await _mediator.Send(new CreateDependentCommand(taxReturnId, model)));

    [SwaggerOperation(Summary = "Replaces a dependent")]
    [HttpPut("{taxReturnId:guid}/dependent/{dependentId:guid}")]
    public async Task<ActionResult<DependentModel>> UpdateDependent(
        [FromRoute][Required] Guid taxReturnId,
        [FromRoute][Required] Guid dependentId,
        [FromBody][Required] DependentWriteModel model)
        => Ok(await _mediator.Send(new UpdateDependentCommand(taxReturnId, dependentId, model)));

    [SwaggerOperation(Summary = "Removes a dependent")]
    [HttpDelete("{taxReturnId:guid}/dependent/{dependentId:guid}")]
    public async Task<ActionResult> DeleteDependent(
        [FromRoute][Required] Guid taxReturnId,
        [FromRoute][Required] Guid dependentId)
    {
        await _mediator.Send(new DeleteDependentCommand(taxReturnId, dependentId));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Adds a W-2 for a filer")]
    [HttpPost("{taxReturnId:guid}/w2")]
    public async Task<ActionResult<W2Model>> CreateW2(
        [FromRoute][Required] Guid taxReturnId,
        [FromBody][Required] W2WriteModel model)
        => Ok(await _mediator.Send(new CreateW2Command(taxReturnId, model)));

    [SwaggerOperation(Summary = "Replaces a W-2")]
    [HttpPut("{taxReturnId:guid}/w2/{w2Id:guid}")]
    public async Task<ActionResult<W2Model>> UpdateW2(
        [FromRoute][Required] Guid taxReturnId,
        [FromRoute][Required] Guid w2Id,
        [FromBody][Required] W2WriteModel model)
        => Ok(await _mediator.Send(new UpdateW2Command(taxReturnId, w2Id, model)));

    [SwaggerOperation(Summary = "Removes a W-2")]
    [HttpDelete("{taxReturnId:guid}/w2/{w2Id:guid}")]
    public async Task<ActionResult> DeleteW2(
        [FromRoute][Required] Guid taxReturnId,
        [FromRoute][Required] Guid w2Id)
    {
        await _mediator.Send(new DeleteW2Command(taxReturnId, w2Id));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Adds a 1099-INT, 1099-DIV, SSA-1099, 1099-R or 1099-G for a filer")]
    [HttpPost("{taxReturnId:guid}/income-document")]
    public async Task<ActionResult<IncomeDocumentModel>> CreateIncomeDocument(
        [FromRoute][Required] Guid taxReturnId,
        [FromBody][Required] IncomeDocumentWriteModel model)
        => Ok(await _mediator.Send(new CreateIncomeDocumentCommand(taxReturnId, model)));

    [SwaggerOperation(Summary = "Replaces an income document")]
    [HttpPut("{taxReturnId:guid}/income-document/{incomeDocumentId:guid}")]
    public async Task<ActionResult<IncomeDocumentModel>> UpdateIncomeDocument(
        [FromRoute][Required] Guid taxReturnId,
        [FromRoute][Required] Guid incomeDocumentId,
        [FromBody][Required] IncomeDocumentWriteModel model)
        => Ok(await _mediator.Send(new UpdateIncomeDocumentCommand(taxReturnId, incomeDocumentId, model)));

    [SwaggerOperation(Summary = "Removes an income document")]
    [HttpDelete("{taxReturnId:guid}/income-document/{incomeDocumentId:guid}")]
    public async Task<ActionResult> DeleteIncomeDocument(
        [FromRoute][Required] Guid taxReturnId,
        [FromRoute][Required] Guid incomeDocumentId)
    {
        await _mediator.Send(new DeleteIncomeDocumentCommand(taxReturnId, incomeDocumentId));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Calculates the return and saves the result as its calculation snapshot")]
    [HttpPost("{taxReturnId:guid}/calculation")]
    public async Task<ActionResult<CalculationModel>> CreateCalculation([FromRoute][Required] Guid taxReturnId)
        => StatusCode(StatusCodes.Status201Created, await _mediator.Send(new CreateCalculationCommand(taxReturnId)));

    [SwaggerOperation(Summary = "Gets the latest calculation snapshot, flagged stale if the return has changed since")]
    [HttpGet("{taxReturnId:guid}/calculation")]
    public async Task<ActionResult<CalculationModel>> GetCalculation([FromRoute][Required] Guid taxReturnId)
        => Ok(await _mediator.Send(new FindCalculationQuery(taxReturnId)));

    [SwaggerOperation(Summary = "Builds the printable PDF packet (filled IRS forms and mailing sheet) from the latest calculation. Nothing is stored")]
    [HttpGet("{taxReturnId:guid}/form")]
    [Produces("application/pdf")]
    public async Task<IActionResult> GetForm([FromRoute][Required] Guid taxReturnId)
    {
        var file = await _mediator.Send(new FindFormQuery(taxReturnId));
        Response.Headers.CacheControl = "no-store";
        return File(file.Content, file.ContentType, file.FileName);
    }
}
