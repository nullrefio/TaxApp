using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 1. Wages, total income and adjusted gross income (no adjustments are in scope).</summary>
public sealed class IncomeStep : ICalculationStep
{
    public string Name => "Income";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var wages = sheet.Set(LineIds.Wages, TaxFormConstants.Form1040, "Wages",
            input.W2s.Sum(w => w.Box1Wages),
            $"Sum of W-2 box 1 across {input.W2s.Count} W-2(s).");

        sheet.Set(LineIds.TotalIncome, TaxFormConstants.Form1040, "Total income", wages,
            "Wages are the only income this app supports.");

        sheet.Set(LineIds.AdjustedGrossIncome, TaxFormConstants.Form1040, "Adjusted gross income",
            sheet.Get(LineIds.TotalIncome),
            "Total income, since no adjustments to income are supported.");
    }
}
