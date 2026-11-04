using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>Form 2441: the credit for child and dependent care expenses. Nonrefundable. W-2 box 10 benefits (Part III) are not supported.</summary>
public sealed class DependentCareCreditStep : ICalculationStep
{
    public string Name => "Child and dependent care credit";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var care = rules.DependentCare;
        var thirteenth = new DateOnly(input.TaxYear - care.QualifyingAge, 12, 31);

        var qualifying = input.Dependents
            .Where(d => d.MonthsLivedWithFiler >= care.MinMonthsLived && (d.IsPermanentlyDisabled || d.DateOfBirth > thirteenth))
            .ToList();
        var withExpenses = input.Dependents.Where(d => d.DependentCareExpenses > 0m).ToList();
        if (withExpenses.Any(d => d.DependentCareExpenses < 0m))
            throw new ReturnInputException("Care expenses cannot be negative.");

        foreach (var d in withExpenses)
            if (!d.IsPermanentlyDisabled && d.DateOfBirth.Year == input.TaxYear - care.QualifyingAge)
                throw new RuleNotSupportedException(GateReasonConstants.DependentCareTurnedThirteen,
                    "A child who turned 13 during the year only counts for care before the birthday.");

        var expenses = withExpenses.Where(qualifying.Contains).Sum(d => d.DependentCareExpenses);
        var limit = qualifying.Count >= 2 ? care.ExpenseLimitTwoOrMore : care.ExpenseLimitOnePerson;
        string? reason = expenses <= 0m ? "No care expenses for a qualifying person." : null;

        var primaryEarned = input.W2s.Where(w => w.FilerRole == FilerRoleConstants.Primary).Sum(w => w.Box1Wages);
        var earned = primaryEarned;
        if (input.FilingStatus == FilingStatusConstants.MarriedFilingJointly)
        {
            var spouseEarned = input.W2s.Where(w => w.FilerRole == FilerRoleConstants.Spouse).Sum(w => w.Box1Wages);
            earned = Math.Min(primaryEarned, spouseEarned);
            if (expenses > 0m && earned <= 0m)
            {
                var student = input.Filers.Any(f => f.IsFullTimeStudent && (primaryEarned <= 0m ? f.Role == FilerRoleConstants.Primary : f.Role == FilerRoleConstants.Spouse));
                if (student)
                    throw new RuleNotSupportedException(GateReasonConstants.DependentCareDeemedIncome,
                        "A student spouse with no earnings is treated as earning a set amount each month.");
                reason = "Both spouses need earned income (a disabled spouse is not covered here).";
            }
        }

        var counted = Math.Min(Math.Min(expenses, limit), Math.Max(0m, earned));
        sheet.Set(LineIds.DependentCareExpenses, TaxFormConstants.Form2441, "Qualified care expenses", reason is null ? counted : 0m,
            reason ?? $"Expenses {StepHelpers.Money(expenses)} for {qualifying.Count} qualifying person(s), capped at {StepHelpers.Money(limit)} and at the lower earned income {StepHelpers.Money(earned)}.");

        var agi = sheet.Get(LineIds.AdjustedGrossIncome);
        var rate = Rate(agi, input.FilingStatus, care);
        sheet.Set(LineIds.DependentCareRate, TaxFormConstants.Form2441, "Credit rate (percent)", rate * 100m, $"Adjusted gross income {StepHelpers.Money(agi)}.");

        var tax = sheet.Get(LineIds.Tax);
        var credit = reason is null ? counted * rate : 0m;
        sheet.Set(LineIds.DependentCareCredit, TaxFormConstants.Schedule3, "Credit for child and dependent care expenses",
            Math.Min(credit, tax), $"{StepHelpers.Money(counted)} x {rate:P0}, limited to the tax {StepHelpers.Money(tax)}.");
    }

    internal static decimal Rate(decimal agi, FilingStatusConstants status, DependentCareRules care)
    {
        var rate = care.MaxRate;
        if (agi > care.FirstStepStart)
            rate = Math.Max(care.FirstFloorRate, rate - 0.01m * Math.Ceiling((agi - care.FirstStepStart) / care.FirstStepWidth));

        var start = care.SecondStepStart.For(status);
        if (agi > start)
            rate = Math.Max(care.SecondFloorRate, care.FirstFloorRate - 0.01m * Math.Ceiling((agi - start) / care.SecondStepWidth.For(status)));
        return rate;
    }
}
