using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 9. W-2 withholding plus the refundable credit, then the refund or the amount owed.</summary>
public sealed class PaymentsStep : ICalculationStep
{
    public string Name => "Payments and result";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var withholding = sheet.Set(LineIds.Withholding, TaxFormConstants.Form1040, "Federal tax withheld",
            input.W2s.Sum(w => w.Box2FederalTaxWithheld),
            $"Sum of W-2 box 2 across {input.W2s.Count} W-2(s).");

        var actc = sheet.Set(LineIds.AdditionalChildTaxCredit, TaxFormConstants.Form1040, "Additional Child Tax Credit",
            sheet.Get(LineIds.AdditionalChildTaxCreditAmount), "From Schedule 8812.");

        var payments = sheet.Set(LineIds.TotalPayments, TaxFormConstants.Form1040, "Total payments",
            withholding + actc, "Withholding plus the Additional Child Tax Credit.");

        var totalTax = sheet.Get(LineIds.TotalTax);
        sheet.Set(LineIds.Refund, TaxFormConstants.Form1040, "Refund",
            Math.Max(0m, payments - totalTax),
            $"Payments {StepHelpers.Money(payments)} minus total tax {StepHelpers.Money(totalTax)}, if positive.");
        sheet.Set(LineIds.AmountOwed, TaxFormConstants.Form1040, "Amount you owe",
            Math.Max(0m, totalTax - payments),
            $"Total tax {StepHelpers.Money(totalTax)} minus payments {StepHelpers.Money(payments)}, if positive.");
    }
}
