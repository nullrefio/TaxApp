using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Step 2. Base standard deduction plus one add-on per age-65 and blind box checked.</summary>
public sealed class StandardDeductionStep : ICalculationStep
{
    public string Name => "Standard deduction";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var regular = rules.StandardDeduction.ForRates(input.FilingStatus);
        var baseAmount = regular;
        var dependentNote = "";
        if (input.Filers.Any(f => f.CanBeClaimedAsDependent))
        {
            var dependent = rules.DependentStandardDeduction;
            var earned = input.W2s.Sum(x => x.Box1Wages);
            baseAmount = Math.Min(regular, Math.Max(dependent.Minimum, earned + dependent.EarnedIncomeAddOn));
            dependentNote = $" Dependent filer: the larger of {StepHelpers.Money(dependent.Minimum)} or earned income " +
                $"{StepHelpers.Money(earned)} plus {StepHelpers.Money(dependent.EarnedIncomeAddOn)}, up to {StepHelpers.Money(regular)}.";
        }
        var seniors = input.Filers.Count(f => StepHelpers.IsSenior(f, input.TaxYear, rules));
        var blind = input.Filers.Count(f => f.IsBlind);
        // IRC 63(f)(3): only an individual who is neither married nor a surviving spouse gets the higher unmarried amount.
        var perCondition = StepHelpers.IsMarried(input.FilingStatus) || input.FilingStatus == FilingStatusConstants.QualifyingSurvivingSpouse
            ? rules.AdditionalStandardDeduction.PerConditionMarried
            : rules.AdditionalStandardDeduction.PerConditionUnmarried;

        sheet.Set(LineIds.StandardDeduction, TaxFormConstants.Form1040, "Standard deduction",
            baseAmount + perCondition * (seniors + blind),
            $"Base {StepHelpers.Money(baseAmount)} for {input.FilingStatus}, plus {StepHelpers.Money(perCondition)} for each of " +
            $"{seniors} filer(s) age 65 or older and {blind} filer(s) who are blind." + dependentNote);
    }
}
