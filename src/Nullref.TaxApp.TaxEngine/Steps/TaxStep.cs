using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 6. Tax from the IRS Tax Table under the table's maximum income, from the rate schedule above it.</summary>
public sealed class TaxStep : ICalculationStep
{
    public string Name => "Tax";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var income = sheet.Get(LineIds.TaxableIncome);
        var (tax, method) = TaxTable.Compute(income, input.FilingStatus, rules);
        sheet.Set(LineIds.Tax, TaxFormConstants.Form1040, "Tax", tax,
            $"{method}, {input.FilingStatus}, taxable income {StepHelpers.Money(income)}.");
    }
}
