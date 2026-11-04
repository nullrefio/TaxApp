using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 8. Total tax: tax minus the nonrefundable credits.</summary>
public sealed class TotalTaxStep : ICalculationStep
{
    public string Name => "Total tax";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var credits = sheet.Set(LineIds.NonrefundableCredits, TaxFormConstants.Form1040, "Child Tax Credit and Credit for Other Dependents",
            sheet.Get(LineIds.NonrefundableCredit), "From Schedule 8812.");

        var tax = sheet.Get(LineIds.Tax);
        sheet.Set(LineIds.TotalTax, TaxFormConstants.Form1040, "Total tax",
            Math.Max(0m, tax - credits),
            $"Tax {StepHelpers.Money(tax)} minus credits {StepHelpers.Money(credits)}.");
    }
}
