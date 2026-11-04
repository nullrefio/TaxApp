using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 9. W-2 withholding plus the refundable credits, then the refund or the amount owed.</summary>
public sealed class PaymentsStep : ICalculationStep
{
    public string Name => "Payments and result";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var withholding = sheet.Set(LineIds.Withholding, TaxFormConstants.Form1040, "Federal tax withheld",
            input.W2s.Sum(w => w.Box2FederalTaxWithheld) + OtherWithholding(input),
            $"W-2 box 2 across {input.W2s.Count} W-2(s) plus withholding on 1099 and SSA-1099 forms ({StepHelpers.Money(OtherWithholding(input))}).");

        var actc = sheet.Set(LineIds.AdditionalChildTaxCredit, TaxFormConstants.Form1040, "Additional Child Tax Credit",
            sheet.Get(LineIds.AdditionalChildTaxCreditAmount), "From Schedule 8812.");

        var eic = sheet.Set(LineIds.EarnedIncomeCreditPayment, TaxFormConstants.Form1040, "Earned income credit",
            sheet.Get(LineIds.EarnedIncomeCredit), "From the Earned Income Credit step.");

        var aotc = sheet.Set(LineIds.EducationRefundableAotcPayment, TaxFormConstants.Form1040, "Refundable American Opportunity Credit",
            sheet.Get(LineIds.EducationRefundableAotc), "From Form 8863.");

        var additionalMedicare = sheet.Set(LineIds.AdditionalMedicareWithholding, TaxFormConstants.Form1040,
            "Additional Medicare Tax withheld", sheet.Get(LineIds.AdditionalMedicareTaxWithheld), "From Form 8959.");

        var excessSs = sheet.Set(LineIds.ExcessSocialSecurityCredit, TaxFormConstants.Form1040,
            "Excess Social Security tax withheld", sheet.Get(LineIds.ExcessSocialSecurity), "From Schedule 3.");

        var estimated = sheet.Set(LineIds.EstimatedPayments, TaxFormConstants.Form1040, "Estimated tax payments",
            input.EstimatedPayments, "Estimated payments made for the year. The underpayment penalty (Form 2210) is not computed; the IRS can figure it and send a bill.");

        var payments = sheet.Set(LineIds.TotalPayments, TaxFormConstants.Form1040, "Total payments",
            withholding + estimated + additionalMedicare + excessSs + actc + eic + aotc,
            "Withholding, estimated payments, Additional Medicare Tax withheld, excess Social Security tax, the Additional Child Tax Credit, the Earned Income Credit and the refundable American Opportunity Credit.");

        var totalTax = sheet.Get(LineIds.TotalTax);
        sheet.Set(LineIds.Refund, TaxFormConstants.Form1040, "Refund",
            Math.Max(0m, payments - totalTax),
            $"Payments {StepHelpers.Money(payments)} minus total tax {StepHelpers.Money(totalTax)}, if positive.");
        sheet.Set(LineIds.AmountOwed, TaxFormConstants.Form1040, "Amount you owe",
            Math.Max(0m, totalTax - payments),
            $"Total tax {StepHelpers.Money(totalTax)} minus payments {StepHelpers.Money(payments)}, if positive.");
    }

    private static decimal OtherWithholding(ReturnInput input)
    {
        var docs = input.IncomeDocuments ?? IncomeDocumentsInput.None;
        return docs.Interest.Sum(i => i.FederalTaxWithheld) + docs.Dividends.Sum(d => d.FederalTaxWithheld)
            + docs.SocialSecurity.Sum(s => s.FederalTaxWithheld) + docs.Retirement.Sum(r => r.FederalTaxWithheld)
            + docs.Unemployment.Sum(u => u.FederalTaxWithheld) + docs.SalesOrNone.Sum(s => s.FederalTaxWithheld);
    }
}
