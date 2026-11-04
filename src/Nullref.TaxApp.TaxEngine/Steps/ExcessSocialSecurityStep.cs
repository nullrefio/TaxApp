using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>
/// Schedule 3 line 11. When one person worked for two or more employers and their Social Security tax
/// (W-2 box 4) adds up to more than the yearly maximum, the excess is a refundable credit. Over-withholding
/// by a single employer is not a credit: the employer has to correct it.
/// </summary>
public sealed class ExcessSocialSecurityStep : ICalculationStep
{
    public string Name => "Excess Social Security tax";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var max = rules.PayrollTax.SocialSecurityMaxTax;
        var excess = 0m;
        var singleEmployerOver = new List<FilerRoleConstants>();

        foreach (var group in input.W2s.GroupBy(w => w.FilerRole))
        {
            var total = group.Sum(w => w.Box4SocialSecurityTaxWithheld);
            if (total <= max) continue;

            if (group.Count() > 1) excess += total - max;
            else singleEmployerOver.Add(group.Key);
        }

        var note = singleEmployerOver.Count == 0
            ? $"Social Security tax over {StepHelpers.Money(max)} for a person with two or more employers."
            : $"Social Security tax over {StepHelpers.Money(max)} for a person with two or more employers. " +
              $"Not counted: one employer withheld more than {StepHelpers.Money(max)} for {string.Join(" and ", singleEmployerOver)}; ask that employer to correct it.";

        sheet.Set(LineIds.ExcessSocialSecurity, TaxFormConstants.Schedule3, "Excess Social Security tax withheld", excess, note);
    }
}
