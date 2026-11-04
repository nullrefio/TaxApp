using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>
/// Form 8959, Parts I and V. Medicare wages over the threshold owe the Additional Medicare Tax (carried to
/// Schedule 2); the part employers already withheld (Medicare tax withheld above 1.45% of Medicare wages)
/// is a payment on Form 1040 line 25c.
/// </summary>
public sealed class AdditionalMedicareTaxStep : ICalculationStep
{
    public string Name => "Additional Medicare Tax";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var payroll = rules.PayrollTax;

        var wages = sheet.Set(LineIds.MedicareWages, TaxFormConstants.Form8959, "Medicare wages and tips",
            input.W2s.Sum(w => w.Box5MedicareWages),
            $"Sum of W-2 box 5 across {input.W2s.Count} W-2(s).");

        var threshold = payroll.AdditionalMedicareThreshold.For(input.FilingStatus);
        sheet.Set(LineIds.MedicareThreshold, TaxFormConstants.Form8959, "Threshold for your filing status", threshold,
            "Fixed by law for each filing status.");

        var over = sheet.Set(LineIds.MedicareWagesOverThreshold, TaxFormConstants.Form8959, "Medicare wages over the threshold",
            Math.Max(0m, wages - threshold),
            $"Medicare wages {StepHelpers.Money(wages)} minus {StepHelpers.Money(threshold)}, if positive.");

        sheet.Set(LineIds.AdditionalMedicareTax, TaxFormConstants.Form8959, "Additional Medicare Tax",
            over * payroll.AdditionalMedicareRate,
            $"{payroll.AdditionalMedicareRate:P1} of {StepHelpers.Money(over)}.");

        var withheld = sheet.Set(LineIds.MedicareTaxWithheld, TaxFormConstants.Form8959, "Medicare tax withheld",
            input.W2s.Sum(w => w.Box6MedicareTaxWithheld),
            "Sum of W-2 box 6.");

        var regular = sheet.Set(LineIds.RegularMedicareTax, TaxFormConstants.Form8959, "Regular Medicare tax on Medicare wages",
            wages * payroll.MedicareRate,
            $"{payroll.MedicareRate:P2} of Medicare wages.");

        sheet.Set(LineIds.AdditionalMedicareTaxWithheld, TaxFormConstants.Form8959, "Additional Medicare Tax withheld",
            Math.Max(0m, withheld - regular),
            $"Medicare tax withheld {StepHelpers.Money(withheld)} minus regular Medicare tax {StepHelpers.Money(regular)}, if positive.");
    }
}
