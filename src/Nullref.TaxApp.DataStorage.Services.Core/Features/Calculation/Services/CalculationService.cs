using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Utilities;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;
using Nullref.TaxApp.Forms;
using Nullref.TaxApp.TaxEngine;
using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Printing;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Services;

public interface ICalculationService
{
    /// <summary>Runs the engine on the saved return and stores the result as the return's calculation snapshot.</summary>
    [CommandMethod]
    Task<CalculationModel> Create(Guid taxReturnId);

    /// <summary>The latest snapshot, flagged stale when the return has changed since.</summary>
    [QueryMethod]
    Task<CalculationModel> Find(Guid taxReturnId);
}

/// <summary>
/// The bridge between a saved return and the pure engine. A gate miss (<see cref="RuleNotSupportedException"/>) or
/// unusable input (<see cref="ReturnInputException"/>) stops the return with a 422 instead of producing a wrong one.
/// Only the latest snapshot is kept.
/// </summary>
[ScopedLifetime]
public class CalculationService : ReturnServiceBase, ICalculationService
{
    private readonly ITaxYearRulesProvider _rulesProvider;

    public CalculationService(IServiceConfiguration serviceConfiguration, ITaxYearRulesProvider rulesProvider)
        : base(serviceConfiguration)
    {
        _rulesProvider = rulesProvider.ThrowIfArgumentNull();
    }

    public async Task<CalculationModel> Create(Guid taxReturnId)
    {
        var entity = await _context.TaxReturn
            .OwnedBy(_userContextService.UserId)
            .Where(x => x.Id == taxReturnId)
            .WithTaxReturnIncludes()
            .Include(x => x.ReturnCalculationList)
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.TaxReturn));

        var stops = entity.EligibilityAnswers.ToStops();
        if (stops.Count > 0)
            ModelErrorCollection.ThrowError($"{stops[0].Title}: {stops[0].FormsNeeded}.");

        if (entity.W2List.Count == 0 && entity.IncomeDocumentList.Count == 0)
            ModelErrorCollection.ThrowError("Enter at least one W-2 or income document before calculating.");

        var rules = GetRules(entity.TaxYear);
        var input = entity.ToEngineInput();

        ReturnWorksheet sheet;
        try
        {
            sheet = ReturnCalculator.Calculate(input, rules);
        }
        catch (RuleNotSupportedException e)
        {
            var stop = e.Reason.ToStop();
            ModelErrorCollection.ThrowError($"{stop.Title}: {stop.FormsNeeded}.");
            throw;
        }
        catch (ReturnInputException e)
        {
            ModelErrorCollection.ThrowError(e.Message);
            throw;
        }

        var rulesVersion = RulesVersion(rules);
        _context.ReturnCalculation.RemoveRange(entity.ReturnCalculationList);

        var calculation = new DbEntity.ReturnCalculation
        {
            TaxReturnId = entity.Id,
            CalculatedTimestamp = _dateService.CurrentDate,
            RulesVersion = rulesVersion,
            InputHash = input.ComputeInputHash(rulesVersion),
            Lines = sheet.ToLines(),
            RefundAmount = sheet.Get(LineIds.Refund),
            AmountOwed = sheet.Get(LineIds.AmountOwed),
        };
        _context.ReturnCalculation.Add(calculation);

        entity.Status = TaxReturnStatusConstants.Ready;
        await _context.SaveChangesAsync();

        var model = calculation.ToModel(isStale: false);
        model.PrintBlocker = PrintBlocker(input, sheet, rules, entity.DependentList.Count);
        return model;
    }

    /// <summary>The same checks printing makes, run early. Nothing is filled in and no SSN is read.</summary>
    private static string? PrintBlocker(ReturnInput input, ReturnWorksheet sheet, TaxYearRules rules, int dependentCount)
    {
        if (dependentCount > HeaderKeys.MaxDependentsPrinted)
            return $"Form 1040 lists {HeaderKeys.MaxDependentsPrinted} dependents and you have {dependentCount}.";

        try
        {
            FormLineBuilder.Build(input, sheet.Lines, rules);
            return null;
        }
        catch (FormNotPrintableException e)
        {
            return e.Message;
        }
    }

    public async Task<CalculationModel> Find(Guid taxReturnId)
    {
        var entity = await _context.TaxReturn
            .AsNoTracking()
            .OwnedBy(_userContextService.UserId)
            .Where(x => x.Id == taxReturnId)
            .WithTaxReturnIncludes()
            .Include(x => x.ReturnCalculationList)
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.TaxReturn));

        var calculation = entity.ReturnCalculationList.OrderByDescending(c => c.CalculatedTimestamp).FirstOrDefault()
                          ?? throw new EntityNotFoundException(nameof(_context.ReturnCalculation));

        var rules = GetRules(entity.TaxYear);
        var hash = entity.ToEngineInput().ComputeInputHash(RulesVersion(rules));
        return calculation.ToModel(isStale: hash != calculation.InputHash);
    }

    private TaxYearRules GetRules(int taxYear)
    {
        try
        {
            return _rulesProvider.Get(taxYear);
        }
        catch (ReturnInputException e)
        {
            ModelErrorCollection.ThrowError(e.Message);
            throw;
        }
    }

    internal static string RulesVersion(TaxYearRules rules) => $"TaxYear{rules.TaxYear}";
}
