using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 5. Total deductions and taxable income (never below zero).</summary>
public sealed class TaxableIncomeStep : ICalculationStep
{
    public string Name => "Taxable income";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var deductions = sheet.Set(LineIds.TotalDeductions, TaxFormConstants.Form1040, "Total deductions",
            sheet.Get(LineIds.StandardDeduction) + sheet.Get(LineIds.Schedule1ADeduction) + sheet.Get(LineIds.CharitableDeduction),
            "Standard deduction, Schedule 1-A deductions and the charitable deduction.");

        var agi = sheet.Get(LineIds.AdjustedGrossIncome);
        sheet.Set(LineIds.TaxableIncome, TaxFormConstants.Form1040, "Taxable income",
            Math.Max(0m, agi - deductions),
            $"Adjusted gross income {StepHelpers.Money(agi)} minus deductions {StepHelpers.Money(deductions)}, not below zero.");
    }
}
