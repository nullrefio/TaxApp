using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Form 8880: the nonrefundable credit for IRA contributions and workplace plan deferrals, 50%, 20% or 10% by income.</summary>
public sealed class SaversCreditStep : ICalculationStep
{
    private static readonly Box12CodeConstants[] DeferralCodes =
        [Box12CodeConstants.D, Box12CodeConstants.E, Box12CodeConstants.F, Box12CodeConstants.G, Box12CodeConstants.S, Box12CodeConstants.AA, Box12CodeConstants.BB];

    public string Name => "Saver's Credit";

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

        var minBirth = new DateOnly(input.TaxYear - r.MinAge, 12, 31);
        var contributions = 0m;
        foreach (var filer in input.Filers)
        {
            if (filer.DateOfBirth > minBirth || filer.IsFullTimeStudent || filer.CanBeClaimedAsDependent)
                continue;

            var saving = input.RetirementSavings?.FirstOrDefault(s => s.Role == filer.Role);
            var iraTotal = saving is null ? 0m : saving.TraditionalIraContribution + saving.RothIraContribution;
            var deferrals = input.W2s.Where(w => w.FilerRole == filer.Role)
                .SelectMany(w => w.Box12Entries).Where(e => DeferralCodes.Contains(e.Code)).Sum(e => e.Amount);
            var net = Math.Max(0m, iraTotal + deferrals - (saving?.TestingPeriodDistributions ?? 0m));
            contributions += Math.Min(net, r.ContributionLimit);
        }

        sheet.Set(LineIds.SaversCreditContributions, TaxFormConstants.Form8880, "Qualifying contributions", contributions,
            $"IRA contributions and plan deferrals less recent distributions, up to {StepHelpers.Money(r.ContributionLimit)} per person; not for students, dependents or anyone under {r.MinAge}.");
        var before = sheet.Set(LineIds.SaversCreditBeforeLimit, TaxFormConstants.Form8880, "Credit before tax limit", contributions * rate,
            $"{StepHelpers.Money(contributions)} x {rate:P0}.");

        var tax = Math.Max(0m, sheet.Get(LineIds.Tax) - sheet.Get(LineIds.DependentCareCredit) - sheet.Get(LineIds.EducationNonrefundable));
        sheet.Set(LineIds.SaversCredit, TaxFormConstants.Schedule3, "Credit for qualified retirement savings contributions",
            Math.Min(before, tax), $"The smaller of the credit {StepHelpers.Money(before)} and the tax left after the care and education credits, {StepHelpers.Money(tax)}.");
    }
}
