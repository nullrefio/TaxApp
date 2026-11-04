using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>The loss to carry to next year (the Capital Loss Carryover Worksheet), short and long term. Output only.</summary>
public sealed class CapitalLossCarryoverStep : ICalculationStep
{
    public string Name => "Capital loss carryover";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var (shortTerm, longTerm) = (0m, 0m);
        if (ScheduleDWorksheet.IsNeeded(input))
        {
            var raw = sheet.Get(LineIds.AdjustedGrossIncome) - sheet.Get(LineIds.TotalDeductions);
            (shortTerm, longTerm) = ScheduleDWorksheet.Carryover(sheet, raw, rules.CapitalGains.LossLimit);
        }

        sheet.Set(LineIds.CapitalLossCarryoverShort, TaxFormConstants.ScheduleD, "Short-term loss to carry to next year", shortTerm,
            "From the Capital Loss Carryover Worksheet; enter it on next year's return.");
        sheet.Set(LineIds.CapitalLossCarryoverLong, TaxFormConstants.ScheduleD, "Long-term loss to carry to next year", longTerm,
            "From the Capital Loss Carryover Worksheet; enter it on next year's return.");
    }
}
