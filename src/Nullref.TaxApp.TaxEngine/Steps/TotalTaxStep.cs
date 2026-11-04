using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Total tax: tax minus the nonrefundable credits, plus the additional taxes on Schedule 2.</summary>
public sealed class TotalTaxStep : ICalculationStep
{
    public string Name => "Total tax";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var credits = sheet.Set(LineIds.NonrefundableCredits, TaxFormConstants.Form1040, "Child Tax Credit and Credit for Other Dependents",
            sheet.Get(LineIds.NonrefundableCredit), "From Schedule 8812.");

        var tax = sheet.Get(LineIds.Tax);
        var savers = sheet.Get(LineIds.DependentCareCredit) + sheet.Get(LineIds.EducationNonrefundable) + sheet.Get(LineIds.SaversCredit);
        var additional = sheet.Get(LineIds.AdditionalMedicareTax) + sheet.Get(LineIds.HsaAdditionalTax)
            + sheet.Get(LineIds.EarlyDistributionTax);
        sheet.Set(LineIds.TotalTax, TaxFormConstants.Form1040, "Total tax",
            Math.Max(0m, tax - savers - credits) + additional,
            $"Tax {StepHelpers.Money(tax)} minus the Schedule 3 credits (care, education and retirement savings) {StepHelpers.Money(savers)} and the Child Tax Credit and Credit for Other Dependents {StepHelpers.Money(credits)}, plus additional taxes of {StepHelpers.Money(additional)} (Schedule 2: Additional Medicare Tax, the HSA distribution tax and the early distribution tax).");
    }
}
