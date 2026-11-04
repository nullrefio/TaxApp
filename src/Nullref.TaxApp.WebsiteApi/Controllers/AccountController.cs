using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Services;
using Swashbuckle.AspNetCore.Annotations;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Commands;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Account.Queries;
using Nullref.TaxApp.DataStorage.Services.Core.Features.PasswordReset.Commands;
using Nullref.TaxApp.WebsiteApi.ServiceInstallers;

namespace Nullref.TaxApp.WebsiteApi.Controllers;

/// <summary>Sign-up, sign-in and the signed-in account.</summary>
[Route($"api/v{{version:apiVersion}}/{ControllerMainPath}")]
[Authorize(Roles = TokenService.AccountRole)]
public class AccountController(IMediator mediator) : AppControllerBase(mediator)
{
    internal const string ControllerMainPath = "account";

    [SwaggerOperation(Summary = "Creates an account and signs it in")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.AuthPolicy)]
    [HttpPost]
    public async Task<ActionResult<TokenModel>> CreateAccount([FromBody][Required] CreateAccountModel model)
        => Ok(await _mediator.Send(new CreateAccountCommand(model)));

    [SwaggerOperation(Summary = "Signs in with email and password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.AuthPolicy)]
    [HttpPost("token")]
    public async Task<ActionResult<TokenModel>> CreateToken([FromBody][Required] LoginModel model)
        => Ok(await _mediator.Send(new CreateTokenAccountCommand(model)));

    [SwaggerOperation(Summary = "Gets the signed-in account")]
    [HttpGet]
    public async Task<ActionResult<AccountModel>> GetAccount()
        => Ok(await _mediator.Send(new GetAccountQuery()));

    [SwaggerOperation(Summary = "Deletes the account and every return it owns. Needs the password again.")]
    [HttpDelete]
    public async Task<ActionResult> DeleteAccount([FromBody][Required] DeleteAccountModel model)
    {
        await _mediator.Send(new DeleteAccountCommand(model));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Requests a password reset email. Always 204, whether or not the email has an account.")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.AuthPolicy)]
    [HttpPost("password-reset")]
    public async Task<ActionResult> CreateNoReturnPasswordReset([FromBody][Required] PasswordResetRequestModel model)
    {
        await _mediator.Send(new CreatePasswordResetCommand(model));
        return NoContent();
    }

    [SwaggerOperation(Summary = "Sets a new password using the emailed token")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiterInstaller.AuthPolicy)]
    [HttpPut("password-reset")]
    public async Task<ActionResult> UpdateNoReturnPasswordReset([FromBody][Required] PasswordResetModel model)
    {
        await _mediator.Send(new UpdatePasswordResetCommand(model));
        return NoContent();
    }
}
