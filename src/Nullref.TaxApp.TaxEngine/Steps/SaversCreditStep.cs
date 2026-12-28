using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Form 8880: the nonrefundable credit for IRA contributions and workplace plan deferrals, 50%, 20% or 10% by income.</summary>
public sealed class SaversCreditStep : ICalculationStep
{
    private static readonly Box12CodeConstants[] DeferralCodes =
        [Box12CodeConstants.D, Box12CodeConstants.E, Box12CodeConstants.F, Box12CodeConstants.G, Box12CodeConstants.S, Box12CodeConstants.AA, Box12CodeConstants.BB, Box12CodeConstants.EE];

    public string Name => "Saver's Credit";

    /// <summary>One person's Form 8880 lines 1 to 6, or null when the person cannot take the credit (under the minimum age, a full-time student or a dependent).</summary>
    public static SaversPerson? Person(ReturnInput input, FilerInput filer, TaxYearRules rules)
    {
        var r = rules.SaversCredit;
        if (filer.DateOfBirth > new DateOnly(input.TaxYear - r.MinAge, 12, 31) || filer.IsFullTimeStudent || filer.CanBeClaimedAsDependent)
            return null;

        var saving = input.RetirementSavings?.FirstOrDefault(s => s.Role == filer.Role);
        var ira = saving is null ? 0m : saving.TraditionalIraContribution + saving.RothIraContribution;
        var deferrals = input.W2s.Where(w => w.FilerRole == filer.Role)
            .SelectMany(w => w.Box12Entries).Where(e => DeferralCodes.Contains(e.Code)).Sum(e => e.Amount);
        var distributions = saving?.TestingPeriodDistributions ?? 0m;
        var net = Math.Max(0m, ira + deferrals - distributions);
        return new SaversPerson(ira, deferrals, distributions, net, Math.Min(net, r.ContributionLimit));
    }

    public sealed record SaversPerson(decimal Ira, decimal Deferrals, decimal Distributions, decimal Net, decimal Counted);

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var r = rules.SaversCredit;
        var agi = sheet.Get(LineIds.AdjustedGrossIncome);
        var status = input.FilingStatus;

        var rate = agi <= r.FiftyPercentMax.For(status) ? 0.5m
            : agi <= r.TwentyPercentMax.For(status) ? 0.2m
            : agi <= r.TenPercentMax.For(status) ? 0.1m
            : 0m;
        sheet.Set(LineIds.SaversCreditRate, TaxFormConstants.Form8880, "Credit rate (percent)", rate * 100m,
            rate == 0m ? $"Income {StepHelpers.Money(agi)} is over {StepHelpers.Money(r.TenPercentMax.For(status))}." : $"Income {StepHelpers.Money(agi)} gives a {rate:P0} rate.");

        var contributions = 0m;
        foreach (var filer in input.Filers)
            contributions += Person(input, filer, rules)?.Counted ?? 0m;

        sheet.Set(LineIds.SaversCreditContributions, TaxFormConstants.Form8880, "Qualifying contributions", contributions,
            $"IRA contributions and plan deferrals less recent distributions, up to {StepHelpers.Money(r.ContributionLimit)} per person; not for students, dependents or anyone under {r.MinAge}.");
        var before = sheet.Set(LineIds.SaversCreditBeforeLimit, TaxFormConstants.Form8880, "Credit before tax limit", contributions * rate,
            $"{StepHelpers.Money(contributions)} x {rate:P0}.");

        var tax = Math.Max(0m, sheet.Get(LineIds.Tax) - sheet.Get(LineIds.DependentCareCredit) - sheet.Get(LineIds.EducationNonrefundable));
        sheet.Set(LineIds.SaversCredit, TaxFormConstants.Schedule3, "Credit for qualified retirement savings contributions",
            Math.Min(before, tax), $"The smaller of the credit {StepHelpers.Money(before)} and the tax left after the care and education credits, {StepHelpers.Money(tax)}.");
    }
}
