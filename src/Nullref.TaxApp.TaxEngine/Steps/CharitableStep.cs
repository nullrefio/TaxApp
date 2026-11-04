using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 4. Non-itemizer cash charitable deduction, capped by filing status.</summary>
public sealed class CharitableStep : ICalculationStep
{
    public string Name => "Charitable deduction";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var cap = rules.Charitable.Cap.For(input.FilingStatus);
        var gifts = Math.Max(0m, input.CharitableCashGifts);
        sheet.Set(LineIds.CharitableDeduction, TaxFormConstants.Form1040, "Charitable contributions",
            Math.Min(gifts, cap),
            $"Cash gifts of {StepHelpers.Money(gifts)}, limited to {StepHelpers.Money(cap)} for {input.FilingStatus}.");
    }
}
