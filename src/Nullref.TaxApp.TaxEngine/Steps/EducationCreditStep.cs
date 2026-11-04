using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Form 8863: the American Opportunity Credit (40% refundable) and the Lifetime Learning Credit.</summary>
public sealed class EducationCreditStep : ICalculationStep
{
    public string Name => "Education credits";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var rule = rules.Education;
        var students = new List<EducationInput>();
        foreach (var filer in input.Filers.Where(f => f.Education is not null))
        {
            var e = filer.Education!;
            if (e.QualifiedExpenses < 0m || e.TaxFreeAssistance < 0m)
                throw new ReturnInputException("Education amounts cannot be negative.");
            // Someone claimed on another return does not take the credit for their own expenses; the person claiming them does.
            if (filer.CanBeClaimedAsDependent)
                continue;
            if (e.ClaimsAotc && input.FilingStatus != FilingStatusConstants.MarriedFilingJointly
                && filer.DateOfBirth > new DateOnly(input.TaxYear - rule.RefundableMinAge, 12, 31))
                throw new RuleNotSupportedException(GateReasonConstants.EducationCreditStudentUnderTwentyFour,
                    "A student under 24 claiming the credit for their own expenses may not get the refundable part.");
            students.Add(e);
        }
        foreach (var dependent in input.Dependents.Where(d => d.Education is not null))
        {
            if (dependent.Education!.QualifiedExpenses < 0m || dependent.Education.TaxFreeAssistance < 0m)
                throw new ReturnInputException("Education amounts cannot be negative.");
            students.Add(dependent.Education);
        }

        static decimal Adjusted(EducationInput e) => Math.Max(0m, e.QualifiedExpenses - e.TaxFreeAssistance);
        var aotcBefore = students.Where(e => e.ClaimsAotc).Sum(e =>
            Math.Min(Adjusted(e), rule.AotcFirstTier) * rule.AotcFirstRate
            + Math.Min(Math.Max(0m, Adjusted(e) - rule.AotcFirstTier), rule.AotcSecondTier) * rule.AotcSecondRate);
        var llcExpenses = students.Where(e => !e.ClaimsAotc).Sum(Adjusted);
        var llcBefore = Math.Min(llcExpenses, rule.LlcMaxExpenses) * rule.LlcRate;

        var magi = sheet.Get(LineIds.AdjustedGrossIncome);
        var start = rule.PhaseOutStart.For(input.FilingStatus);
        var end = rule.PhaseOutEnd.For(input.FilingStatus);
        var factor = magi <= start ? 1m : magi >= end ? 0m : Math.Round((end - magi) / (end - start), 3, MidpointRounding.AwayFromZero);

        var aotc = sheet.Set(LineIds.EducationAotc, TaxFormConstants.Form8863, "American Opportunity Credit", aotcBefore * factor,
            $"Per student 100% of the first {StepHelpers.Money(rule.AotcFirstTier)} and 25% of the next {StepHelpers.Money(rule.AotcSecondTier)}; income factor {factor:0.###} ({StepHelpers.Money(start)} to {StepHelpers.Money(end)}).");
        var llc = sheet.Set(LineIds.EducationLlc, TaxFormConstants.Form8863, "Lifetime Learning Credit", llcBefore * factor,
            $"{rule.LlcRate:P0} of up to {StepHelpers.Money(rule.LlcMaxExpenses)} of expenses; income factor {factor:0.###}.");

        var refundable = sheet.Set(LineIds.EducationRefundableAotc, TaxFormConstants.Form1040, "Refundable American Opportunity Credit",
            aotc * rule.AotcRefundableRate, $"{rule.AotcRefundableRate:P0} of the American Opportunity Credit; paid even when it exceeds the tax.");

        var available = Math.Max(0m, sheet.Get(LineIds.Tax) - sheet.Get(LineIds.DependentCareCredit));
        var nonrefundable = (sheet.Get(LineIds.EducationAotc) - refundable) + llc;
        sheet.Set(LineIds.EducationNonrefundable, TaxFormConstants.Schedule3, "Education credits", Math.Min(nonrefundable, available),
            $"The rest of the American Opportunity Credit plus the Lifetime Learning Credit, limited to the tax left {StepHelpers.Money(available)}.");
    }
}
