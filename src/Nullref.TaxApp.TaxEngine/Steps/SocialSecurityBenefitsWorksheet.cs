using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>The Social Security Benefits Worksheet (Form 1040 instructions, Publication 915): the taxable part of benefits.</summary>
internal static class SocialSecurityBenefitsWorksheet
{
    /// <param name="otherIncome">Worksheet line 3: income other than Social Security (Form 1040 lines 1z, 2b, 3b, 4b, 5b, 7 and 8).</param>
    /// <param name="taxExemptInterest">Line 4.</param>
    /// <param name="adjustments">Line 6: the Schedule 1 adjustments that count (not student loan interest).</param>
    public static decimal Compute(ReturnWorksheet sheet, FilingStatusConstants status, TaxYearRules rules,
        decimal benefits, decimal otherIncome, decimal taxExemptInterest, decimal adjustments)
    {
        if (benefits <= 0m)
            return 0m;

        var r = rules.SocialSecurityBenefits;
        decimal Line(int n, string label, decimal amount, string how)
            => sheet.Set(LineIds.SocialSecurityWorksheet(n), TaxFormConstants.Worksheet, $"Social Security Benefits Worksheet line {n}: {label}", amount, how);

        var l1 = Line(1, "net benefits (SSA-1099 box 5)", benefits, "Total of the benefits shown on Form SSA-1099.");
        var l2 = Line(2, "half of benefits", l1 * r.LowerTierRate, "Line 1 times 50%.");
        var l3 = Line(3, "other income", otherIncome, "Wages, interest, dividends, retirement income, capital gain distributions and Schedule 1 income.");
        var l4 = Line(4, "tax-exempt interest", taxExemptInterest, "Form 1040 line 2a.");
        var l5 = Line(5, "total", l2 + l3 + l4, "Lines 2, 3 and 4 added.");
        var l6 = Line(6, "adjustments", adjustments, "Schedule 1 adjustments to income that count here.");
        var l7 = Line(7, "line 5 minus line 6", Math.Max(0m, l5 - l6), "Not below zero.");

        decimal taxable;
        if (l7 <= 0m)
            taxable = 0m;
        else
        {
            var baseAmount = r.BaseAmount.ForRates(status);
            var adjustedBase = r.AdjustedBaseAmount.ForRates(status);
            var l8 = Line(8, "base amount", baseAmount, "Fixed by law for the filing status.");
            var l9 = Line(9, "line 7 minus line 8", Math.Max(0m, l7 - l8), "Not below zero.");
            if (l9 <= 0m)
                taxable = 0m;
            else
            {
                var l10 = Line(10, "width of the 50% tier", adjustedBase - baseAmount, "The adjusted base amount minus the base amount.");
                var l11 = Line(11, "line 9 over line 10", Math.Max(0m, l9 - l10), "Not below zero.");
                var l12 = Line(12, "smaller of lines 9 and 10", Math.Min(l9, l10), "Income in the 50% tier.");
                var l13 = Line(13, "half of line 12", l12 * r.LowerTierRate, "Line 12 times 50%.");
                var l14 = Line(14, "smaller of lines 2 and 13", Math.Min(l2, l13), "Half the benefits at most.");
                var l15 = Line(15, "85% of line 11", l11 * r.UpperTierRate, "Line 11 times 85%.");
                var l16 = Line(16, "lines 14 and 15 added", l14 + l15, "");
                var l17 = Line(17, "85% of benefits", l1 * r.UpperTierRate, "Line 1 times 85%.");
                taxable = Line(18, "taxable benefits", Math.Min(l16, l17), "The smaller of lines 16 and 17.");
                return taxable;
            }
        }

        return sheet.Set(LineIds.SocialSecurityWorksheet(18), TaxFormConstants.Worksheet,
            "Social Security Benefits Worksheet line 18: taxable benefits", taxable,
            "Income is under the base amount, so none of the benefits are taxable.");
    }
}
