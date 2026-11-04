using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>The IRA deduction (Publication 590-A) and the student loan interest deduction (Publication 970).</summary>
internal static class RetirementDeductions
{
    /// <summary>The IRA deduction per person, written to the sheet. Anything that needs Form 8606 or 5329 is a hard stop.</summary>
    /// <param name="magi">Income less educator, HSA and early withdrawal penalty adjustments; student loan interest is not subtracted.</param>
    public static decimal Ira(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules, decimal magi, decimal socialSecurityBenefits)
    {
        var ira = rules.Ira;
        var savings = input.RetirementSavings ?? [];
        var contributions = savings.Where(s => s.TraditionalIraContribution > 0m || s.RothIraContribution > 0m).ToList();
        if (contributions.Count == 0)
            return sheet.Set(LineIds.IraDeduction, TaxFormConstants.Schedule1, "IRA deduction", 0m, "No IRA contributions.");

        foreach (var s in savings)
        {
            if (s.TraditionalIraContribution < 0m || s.RothIraContribution < 0m || s.TestingPeriodDistributions < 0m)
                throw new ReturnInputException("Retirement saving amounts cannot be negative.");
            if (input.Filers.All(f => f.Role != s.Role))
                throw new ReturnInputException($"Retirement savings belong to the {s.Role} filer, who is not on this return.");
        }

        var oldEnough = new DateOnly(input.TaxYear - ira.CatchUpAge, 12, 31);
        var compensation = input.W2s.Sum(w => w.Box1Wages);
        var joint = input.FilingStatus is FilingStatusConstants.MarriedFilingJointly;
        var total = 0m;

        foreach (var s in contributions)
        {
            var filer = input.Filers.First(f => f.Role == s.Role);
            var limit = ira.ContributionLimit + (filer.DateOfBirth <= oldEnough ? ira.CatchUpAmount : 0m);
            var all = s.TraditionalIraContribution + s.RothIraContribution;
            if (all > limit)
                throw new RuleNotSupportedException(GateReasonConstants.IraContributionNotSupported,
                    $"IRA contributions of {StepHelpers.Money(all)} are over the {StepHelpers.Money(limit)} limit; the excess needs Form 5329.");

            if (s.RothIraContribution > 0m && magi > ira.RothPhaseOutStart.ForRates(input.FilingStatus))
                throw new RuleNotSupportedException(GateReasonConstants.IraContributionNotSupported,
                    "A Roth IRA contribution with income this high may be limited or excess, which needs Form 5329.");
        }

        var allContributions = contributions.Sum(s => s.TraditionalIraContribution + s.RothIraContribution);
        var comp = joint ? compensation : input.W2s.Where(w => w.FilerRole == FilerRoleConstants.Primary).Sum(w => w.Box1Wages);
        if (allContributions > comp)
            throw new RuleNotSupportedException(GateReasonConstants.IraContributionNotSupported,
                $"IRA contributions of {StepHelpers.Money(allContributions)} are more than the wages {StepHelpers.Money(comp)} that support them; the excess needs Form 5329.");

        foreach (var s in contributions.Where(c => c.TraditionalIraContribution > 0m))
        {
            var filer = input.Filers.First(f => f.Role == s.Role);
            var limit = ira.ContributionLimit + (filer.DateOfBirth <= oldEnough ? ira.CatchUpAmount : 0m);
            var covered = input.W2s.Any(w => w.FilerRole == s.Role && w.IsRetirementPlan);
            var spouseCovered = joint && input.W2s.Any(w => w.FilerRole != s.Role && w.IsRetirementPlan);

            decimal start, end;
            string basis;
            if (covered)
            {
                start = ira.CoveredPhaseOutStart.ForRates(input.FilingStatus);
                end = ira.CoveredPhaseOutEnd.ForRates(input.FilingStatus);
                basis = "covered by a workplace plan";
            }
            else if (spouseCovered)
            {
                start = ira.SpouseCoveredPhaseOutStart;
                end = ira.SpouseCoveredPhaseOutEnd;
                basis = "not covered, but the spouse is";
            }
            else
            {
                start = end = decimal.MaxValue;
                basis = "not covered by a workplace plan";
            }

            var deductibleLimit = limit;
            if (magi >= end)
                deductibleLimit = 0m;
            else if (magi > start)
            {
                var reduced = limit * (end - magi) / (end - start);
                reduced = Math.Ceiling(reduced / ira.ReductionRounding) * ira.ReductionRounding;
                deductibleLimit = Math.Max(reduced, ira.MinimumReducedLimit);
            }

            if (s.TraditionalIraContribution > deductibleLimit)
                throw new RuleNotSupportedException(GateReasonConstants.IraContributionNotSupported,
                    "Part of the traditional IRA contribution is not deductible, which needs Form 8606 to track the basis.");

            var deduction = sheet.Set(LineIds.Ira(s.Role), TaxFormConstants.Schedule1, $"IRA deduction ({s.Role})", s.TraditionalIraContribution,
                $"Fully deductible: {basis}, income {StepHelpers.Money(magi)}, deduction limit {StepHelpers.Money(deductibleLimit)}.");
            total += deduction;
        }

        if (total > 0m && socialSecurityBenefits > 0m)
            throw new RuleNotSupportedException(GateReasonConstants.IraDeductionWithSocialSecurity,
                "An IRA deduction together with Social Security benefits needs the circular worksheets in Publication 590-A.");

        return sheet.Set(LineIds.IraDeduction, TaxFormConstants.Schedule1, "IRA deduction", total, "Traditional IRA contributions that are fully deductible.");
    }

    public static decimal StudentLoan(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules, decimal magi)
    {
        var rule = rules.StudentLoanInterest;
        if (input.StudentLoanInterest < 0m)
            throw new ReturnInputException("Student loan interest cannot be negative.");
        if (input.StudentLoanInterest == 0m)
            return sheet.Set(LineIds.StudentLoanInterestDeduction, TaxFormConstants.Schedule1, "Student loan interest deduction", 0m, "No student loan interest.");

        if (input.Filers.Any(f => f.CanBeClaimedAsDependent))
            return sheet.Set(LineIds.StudentLoanInterestDeduction, TaxFormConstants.Schedule1, "Student loan interest deduction", 0m,
                "Someone who can be claimed as a dependent on another return cannot take this deduction.");

        var most = Math.Min(input.StudentLoanInterest, rule.MaxDeduction);
        var start = rule.PhaseOutStart.For(input.FilingStatus);
        var end = rule.PhaseOutEnd.For(input.FilingStatus);
        if (magi <= start)
            return sheet.Set(LineIds.StudentLoanInterestDeduction, TaxFormConstants.Schedule1, "Student loan interest deduction", most,
                $"Interest up to {StepHelpers.Money(rule.MaxDeduction)}; income {StepHelpers.Money(magi)} is under {StepHelpers.Money(start)}, so no reduction.");
        if (magi >= end)
            return sheet.Set(LineIds.StudentLoanInterestDeduction, TaxFormConstants.Schedule1, "Student loan interest deduction", 0m,
                $"Income {StepHelpers.Money(magi)} is {StepHelpers.Money(end)} or more.");

        var ratio = Math.Round((magi - start) / (end - start), 3, MidpointRounding.AwayFromZero);
        return sheet.Set(LineIds.StudentLoanInterestDeduction, TaxFormConstants.Schedule1, "Student loan interest deduction", most - most * ratio,
            $"{StepHelpers.Money(most)} reduced by {ratio:P1} because income {StepHelpers.Money(magi)} is between {StepHelpers.Money(start)} and {StepHelpers.Money(end)}.");
    }
}
