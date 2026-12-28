using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>
/// Step 7. Schedule 8812: Child Tax Credit and Credit for Other Dependents (phased out by income),
/// the part limited by tax, and the refundable Additional Child Tax Credit.
/// </summary>
public sealed class Schedule8812Step : ICalculationStep
{
    internal static readonly HashSet<DependentRelationshipConstants> ChildRelationships =
    [
        DependentRelationshipConstants.Child,
        DependentRelationshipConstants.Stepchild,
        DependentRelationshipConstants.FosterChild,
        DependentRelationshipConstants.Sibling,
        DependentRelationshipConstants.DescendantOfChildOrSibling,
    ];

    public string Name => "Schedule 8812";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var ctc = rules.ChildTaxCredit;

        var qualifyingChildren = input.Dependents.Count(d => IsQualifyingChild(d, input.TaxYear, rules));
        var otherDependents = input.Dependents.Count - qualifyingChildren;

        sheet.Set(LineIds.QualifyingChildren, TaxFormConstants.Schedule8812, "Qualifying children", qualifyingChildren,
            $"Dependents under {ctc.ChildMaxAge + 1} at year end with an SSN valid for work who lived with the filer at least {ctc.MinMonthsLivedForChild} months.");
        sheet.Set(LineIds.OtherDependents, TaxFormConstants.Schedule8812, "Other dependents", otherDependents,
            "Every other dependent claimed.");

        var before = ctc.CreditPerChild * qualifyingChildren + ctc.CreditPerOtherDependent * otherDependents;
        sheet.Set(LineIds.CreditBeforePhaseOut, TaxFormConstants.Schedule8812, "Credits before income limit", before,
            $"{qualifyingChildren} x {StepHelpers.Money(ctc.CreditPerChild)} plus {otherDependents} x {StepHelpers.Money(ctc.CreditPerOtherDependent)}.");

        var agi = sheet.Get(LineIds.AdjustedGrossIncome);
        var threshold = ctc.PhaseOutThreshold.For(input.FilingStatus);
        var reduction = StepHelpers.PhaseOutReduction(agi, threshold, ctc.PhaseOutStepAmount, ctc.PhaseOutReductionPerStep);
        var after = sheet.Set(LineIds.CreditAfterPhaseOut, TaxFormConstants.Schedule8812, "Credits after income limit",
            Math.Max(0m, before - reduction),
            reduction == 0
                ? $"Income does not exceed {StepHelpers.Money(threshold)}, so there is no reduction."
                : $"Reduced by {StepHelpers.Money(reduction)} ({StepHelpers.Money(ctc.PhaseOutReductionPerStep)} per {StepHelpers.Money(ctc.PhaseOutStepAmount)} or part over {StepHelpers.Money(threshold)}).");

        var tax = sheet.Get(LineIds.Tax) - sheet.Get(LineIds.DependentCareCredit) - sheet.Get(LineIds.EducationNonrefundable) - sheet.Get(LineIds.SaversCredit);
        var nonrefundable = sheet.Set(LineIds.NonrefundableCredit, TaxFormConstants.Schedule8812, "Credit limited by tax",
            Math.Min(after, tax),
            $"The smaller of the credits {StepHelpers.Money(after)} and the tax after the Schedule 3 credits {StepHelpers.Money(tax)}.");

        // Only the Child Tax Credit portion can be refunded; the Credit for Other Dependents cannot.
        var remaining = after - nonrefundable;
        var ctcPortionRemaining = Math.Min(remaining, ctc.CreditPerChild * qualifyingChildren);
        var perChildCap = ctc.RefundablePerChild * qualifyingChildren;

        var earnedIncome = input.W2s.Sum(w => w.Box1Wages);
        var formulaA = ReturnWorksheet.Round(ctc.EarnedIncomeRate * Math.Max(0m, earnedIncome - ctc.EarnedIncomeFloor));
        var limit = formulaA;
        var limitNote = $"{ctc.EarnedIncomeRate:P0} of earned income {StepHelpers.Money(earnedIncome)} over {StepHelpers.Money(ctc.EarnedIncomeFloor)}";
        if (qualifyingChildren >= ctc.ThreeChildMinimum)
        {
            // Part II-B: Social Security and Medicare tax withheld (line 21), less the Earned Income Credit and the excess
            // Social Security credit (line 24), and never below zero (line 25).
            var payrollTax = Math.Max(0m, input.W2s.Sum(w => w.Box4SocialSecurityTaxWithheld + w.Box6MedicareTaxWithheld)
                - sheet.Get(LineIds.EarnedIncomeCredit) - sheet.Get(LineIds.ExcessSocialSecurity));
            if (payrollTax > limit)
            {
                limit = payrollTax;
                limitNote = $"Social Security and Medicare tax withheld {StepHelpers.Money(payrollTax)} (larger than the earned income formula, allowed with {ctc.ThreeChildMinimum} or more children)";
            }
        }

        var refundable = Math.Max(0m, Math.Min(Math.Min(ctcPortionRemaining, perChildCap), limit));
        sheet.Set(LineIds.AdditionalChildTaxCreditLimit, TaxFormConstants.Schedule8812, "Refundable limit", limit, limitNote + ".");
        sheet.Set(LineIds.AdditionalChildTaxCreditAmount, TaxFormConstants.Schedule8812, "Additional Child Tax Credit", refundable,
            $"The smallest of the unused Child Tax Credit {StepHelpers.Money(ctcPortionRemaining)}, {StepHelpers.Money(ctc.RefundablePerChild)} per qualifying child " +
            $"({StepHelpers.Money(perChildCap)}) and the earned income limit {StepHelpers.Money(limit)}.");
    }

    public static bool IsQualifyingChild(DependentInput dependent, int taxYear, TaxYearRules rules)
        => ChildRelationships.Contains(dependent.Relationship)
           && StepHelpers.IsChildAge(dependent.DateOfBirth, taxYear, rules)
           && dependent.HasWorkValidSsn
           && dependent.MonthsLivedWithFiler >= rules.ChildTaxCredit.MinMonthsLivedForChild;
}
