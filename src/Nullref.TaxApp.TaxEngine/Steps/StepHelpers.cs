using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;

namespace Nullref.TaxApp.TaxEngine.Steps;

internal static class StepHelpers
{
    public static string Money(decimal amount) => amount.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-US"));

    public static bool IsMarried(FilingStatusConstants status) => status == FilingStatusConstants.MarriedFilingJointly;

    /// <summary>65 or older at the end of the year; the IRS counts someone born on January 1 as already 65 at year end.</summary>
    public static bool IsSenior(FilerInput filer, int taxYear, TaxYearRules rules)
        => filer.DateOfBirth <= new DateOnly(taxYear - rules.AdditionalStandardDeduction.SeniorAge + 1, 1, 1);

    /// <summary>Under the child age limit on December 31 of the tax year.</summary>
    public static bool IsChildAge(DateOnly dateOfBirth, int taxYear, TaxYearRules rules)
        => dateOfBirth > new DateOnly(taxYear - rules.ChildTaxCredit.ChildMaxAge - 1, 12, 31);

    public static decimal PhaseOutReduction(decimal magi, decimal threshold, decimal stepAmount, decimal reductionPerStep)
        => magi <= threshold ? 0m : Math.Ceiling((magi - threshold) / stepAmount) * reductionPerStep;

    public static decimal SumBox12(ReturnInput input, Box12CodeConstants code)
        => input.W2s.SelectMany(w => w.Box12Entries).Where(e => e.Code == code).Sum(e => e.Amount);
}
