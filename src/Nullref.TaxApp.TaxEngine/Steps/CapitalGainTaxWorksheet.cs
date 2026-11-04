using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>The Qualified Dividends and Capital Gain Tax Worksheet (Form 1040 instructions), without Schedule D or Form 4952.</summary>
internal static class CapitalGainTaxWorksheet
{
    public static decimal Compute(ReturnWorksheet sheet, FilingStatusConstants status, TaxYearRules rules,
        decimal taxableIncome, decimal qualifiedDividends, decimal capitalGainDistributions)
    {
        var gains = rules.CapitalGains;
        decimal Line(int n, string label, decimal amount, string how)
            => sheet.Set(LineIds.CapitalGainWorksheet(n), TaxFormConstants.Worksheet, $"Capital gain tax worksheet line {n}: {label}", amount, how);

        var l1 = Line(1, "taxable income", taxableIncome, "Form 1040 line 15.");
        var l2 = Line(2, "qualified dividends", qualifiedDividends, "Form 1040 line 3a.");
        var l3 = Line(3, "net capital gain", capitalGainDistributions, "Capital gain distributions on Form 1040 line 7, or the smaller of Schedule D lines 15 and 16.");
        var l4 = Line(4, "lines 2 and 3 added", l2 + l3, "");
        var l5 = Line(5, "line 1 minus line 4", Math.Max(0m, l1 - l4), "Income taxed at ordinary rates; not below zero.");
        var l6 = Line(6, "top of the 0% rate", gains.ZeroRateMax.ForRates(status), "For the filing status.");
        var l7 = Line(7, "smaller of lines 1 and 6", Math.Min(l1, l6), "");
        var l8 = Line(8, "smaller of lines 5 and 7", Math.Min(l5, l7), "");
        var l9 = Line(9, "taxed at 0%", l7 - l8, "Line 7 minus line 8.");
        var l10 = Line(10, "smaller of lines 1 and 4", Math.Min(l1, l4), "");
        var l11 = Line(11, "line 9", l9, "");
        var l12 = Line(12, "line 10 minus line 11", l10 - l11, "Income taxed at 15% or 20%.");
        var l13 = Line(13, "top of the 15% rate", gains.FifteenRateMax.ForRates(status), "For the filing status.");
        var l14 = Line(14, "smaller of lines 1 and 13", Math.Min(l1, l13), "");
        var l15 = Line(15, "lines 5 and 9 added", l5 + l9, "");
        var l16 = Line(16, "line 14 minus line 15", Math.Max(0m, l14 - l15), "Not below zero.");
        var l17 = Line(17, "taxed at 15%", Math.Min(l12, l16), "The smaller of lines 12 and 16.");
        var l18 = Line(18, "tax at 15%", l17 * gains.FifteenRate, "Line 17 times 15%.");
        var l19 = Line(19, "lines 9 and 17 added", l9 + l17, "");
        var l20 = Line(20, "taxed at 20%", l10 - l19, "Line 10 minus line 19.");
        var l21 = Line(21, "tax at 20%", l20 * gains.TwentyRate, "Line 20 times 20%.");
        var (tax22, method22) = TaxTable.Compute(l5, status, rules);
        var l22 = Line(22, "tax on line 5", tax22, $"{method22}.");
        var l23 = Line(23, "lines 18, 21 and 22 added", l18 + l21 + l22, "");
        var (tax24, method24) = TaxTable.Compute(l1, status, rules);
        var l24 = Line(24, "tax on line 1", tax24, $"{method24}.");
        return Line(25, "tax", Math.Min(l23, l24), "The smaller of lines 23 and 24.");
    }
}
