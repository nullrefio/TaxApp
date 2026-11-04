using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 1. Wages, total income, adjustments (educator expenses) and adjusted gross income.</summary>
public sealed class IncomeStep : ICalculationStep
{
    public string Name => "Income";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var wages = sheet.Set(LineIds.Wages, TaxFormConstants.Form1040, "Wages",
            input.W2s.Sum(w => w.Box1Wages),
            $"Sum of W-2 box 1 across {input.W2s.Count} W-2(s).");

        var hsaIncome = sheet.Get(LineIds.HsaTaxableDistributions);
        sheet.Set(LineIds.TotalIncome, TaxFormConstants.Form1040, "Total income", wages + hsaIncome,
            $"Wages plus taxable HSA distributions of {StepHelpers.Money(hsaIncome)} (Schedule 1).");

        var educator = sheet.Set(LineIds.EducatorExpenses, TaxFormConstants.Schedule1, "Educator expenses",
            input.Filers.Where(f => f.IsEligibleEducator).Sum(f => Math.Min(f.EducatorExpenses, rules.EducatorExpenses.PerEducator)),
            $"Each eligible educator's expenses, up to {StepHelpers.Money(rules.EducatorExpenses.PerEducator)} per person.");

        var hsa = sheet.Get(LineIds.HsaDeduction);
        var adjustments = sheet.Set(LineIds.AdjustmentsToIncome, TaxFormConstants.Form1040, "Adjustments to income",
            educator + hsa, $"Schedule 1 Part II: educator expenses {StepHelpers.Money(educator)} and HSA deduction {StepHelpers.Money(hsa)}.");

        sheet.Set(LineIds.AdjustedGrossIncome, TaxFormConstants.Form1040, "Adjusted gross income",
            Math.Max(0m, sheet.Get(LineIds.TotalIncome) - adjustments),
            $"Total income minus adjustments of {StepHelpers.Money(adjustments)}.");
    }
}
