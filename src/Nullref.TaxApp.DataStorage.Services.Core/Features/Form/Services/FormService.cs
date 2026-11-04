using Microsoft.Extensions.Logging;
using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Utilities;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Form.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Form.Utilities;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;
using Nullref.TaxApp.Forms;
using Nullref.TaxApp.TaxEngine;
using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Steps;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Form.Services;

public interface IFormService
{
    /// <summary>
    /// Builds the printable packet (filled IRS forms plus the mailing sheet) from the return's latest calculation.
    /// Nothing is stored. A missing or stale calculation, a missing SSN or an uninstalled IRS form is a 422.
    /// </summary>
    [QueryMethod]
    Task<FormFileModel> Find(Guid taxReturnId);
}

/// <summary>
/// The only place social security numbers are decrypted. They go into the PDF in memory and are never logged or stored.
/// </summary>
[ScopedLifetime]
public class FormService : ReturnServiceBase, IFormService
{
    private readonly ITaxYearRulesProvider _rulesProvider;
    private readonly PacketBuilder _packetBuilder;

    public FormService(IServiceConfiguration serviceConfiguration, ITaxYearRulesProvider rulesProvider, PacketBuilder packetBuilder)
        : base(serviceConfiguration)
    {
        _rulesProvider = rulesProvider.ThrowIfArgumentNull();
        _packetBuilder = packetBuilder.ThrowIfArgumentNull();
    }

    public async Task<FormFileModel> Find(Guid taxReturnId)
    {
        var entity = await _context.TaxReturn
            .AsNoTracking()
            .OwnedBy(_userContextService.UserId)
            .Where(x => x.Id == taxReturnId)
            .WithTaxReturnIncludes()
            .Include(x => x.ReturnCalculationList)
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.TaxReturn));

        var calculation = entity.ReturnCalculationList.OrderByDescending(c => c.CalculatedTimestamp).FirstOrDefault();
        if (calculation is null)
            ModelErrorCollection.ThrowError("Calculate the return before printing it.");

        TaxYearRules rules;
        try
        {
            rules = _rulesProvider.Get(entity.TaxYear);
        }
        catch (ReturnInputException e)
        {
            ModelErrorCollection.ThrowError(e.Message);
            throw;
        }

        var hash = entity.ToEngineInput().ComputeInputHash(CalculationService.RulesVersion(rules));
        if (hash != calculation!.InputHash)
            ModelErrorCollection.ThrowError("The return has changed since it was calculated. Calculate it again before printing.");

        var primaryFiler = entity.FilerList.FirstOrDefault(f => f.Role == FilerRoleConstants.Primary);
        if (primaryFiler is null)
            ModelErrorCollection.ThrowError("Enter the filer before printing.");

        var spouseFiler = entity.FilerList.FirstOrDefault(f => f.Role == FilerRoleConstants.Spouse);

        var primary = ToPerson(primaryFiler!.FirstName, primaryFiler.LastName, primaryFiler.SsnEncrypted);
        var spouse = spouseFiler is null ? null : ToPerson(spouseFiler.FirstName, spouseFiler.LastName, spouseFiler.SsnEncrypted);

        var dependents = entity.DependentList
            .OrderBy(d => d.DateOfBirth).ThenBy(d => d.FirstName)
            .Select(d => new DependentForPacket(
                ToPerson(d.FirstName, d.LastName, d.SsnEncrypted),
                d.Relationship,
                Schedule8812Step.IsQualifyingChild(
                    new DependentInput(d.DateOfBirth.AsDateOnly(), d.Relationship, d.MonthsLivedWithFiler, d.HasWorkValidSsn),
                    entity.TaxYear,
                    rules)))
            .ToList();

        var data = PacketDataBuilder.Build(entity, calculation.Lines, primary, spouse, dependents, calculation.RefundAmount, calculation.AmountOwed);

        FieldMap map;
        try
        {
            map = FieldMap.LoadEmbedded(entity.TaxYear);
        }
        catch (InvalidOperationException)
        {
            ModelErrorCollection.ThrowError($"Printing is not available for tax year {entity.TaxYear} yet.");
            throw;
        }

        byte[] bytes;
        try
        {
            bytes = _packetBuilder.Build(data, map);
        }
        catch (FormTemplateException e)
        {
            // The message names a form or field, never taxpayer data.
            _logger.LogError(e, "The {TaxYear} form packet could not be built", entity.TaxYear);
            ModelErrorCollection.ThrowError($"Printing is not available for tax year {entity.TaxYear} yet: {e.Message}");
            throw;
        }

        return new FormFileModel
        {
            Content = bytes,
            FileName = $"{entity.TaxYear}-form-1040-packet.pdf",
            ContentType = "application/pdf",
        };
    }

    private PersonForPacket ToPerson(string firstName, string lastName, string? ssnEncrypted)
    {
        if (string.IsNullOrEmpty(ssnEncrypted))
            ModelErrorCollection.ThrowError($"Enter the social security number for {firstName} before printing.");

        return new PersonForPacket(firstName, lastName, _secretProtector.Unprotect(ssnEncrypted!));
    }
}
