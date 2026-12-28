using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>The Earned Income Credit (Schedule EIC and the EIC Table). Refundable; the table is reproduced by computing at the midpoint of each $50 row.</summary>
public sealed class EarnedIncomeCreditStep : ICalculationStep
{
    public string Name => "Earned Income Credit";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var eitc = rules.Eitc;
        var children = input.Dependents.Where(d => IsQualifyingChild(d, input, rules)).ToList();
        var counted = Math.Min(children.Count, eitc.MaxChildrenCounted);
        sheet.Set(LineIds.EicQualifyingChildren, TaxFormConstants.ScheduleEic, "EIC qualifying children", counted,
            $"Children under {eitc.ChildAgeLimit} (under {eitc.StudentAgeLimit} if students, any age if permanently disabled), younger than the filer, who lived with the filer at least {eitc.MinMonthsLived} months and have an SSN valid for work.");

        var earned = sheet.Set(LineIds.EicEarnedIncome, TaxFormConstants.ScheduleEic, "Earned income", input.W2s.Sum(w => w.Box1Wages), "Wages from W-2 box 1.");
        var agi = sheet.Get(LineIds.AdjustedGrossIncome);

        string? reason = null;
        if (earned <= 0m)
            reason = "There is no earned income.";
        else if (input.Filers.Any(f => !f.HasWorkValidSsn))
            reason = "Every person on the return needs a Social Security number valid for work.";
        else if (sheet.Get(LineIds.InvestmentIncome) + sheet.Get(LineIds.TaxExemptInterest) > eitc.InvestmentIncomeLimit)
            reason = $"Investment income is over {StepHelpers.Money(eitc.InvestmentIncomeLimit)}.";
        else if (counted == 0 && !MeetsChildlessRules(input, eitc))
            reason = $"Without a qualifying child, a filer must be {eitc.MinAgeWithoutChildren} to {eitc.MaxAgeWithoutChildren} and not claimable as a dependent.";

        if (reason is not null)
        {
            sheet.Set(LineIds.EarnedIncomeCredit, TaxFormConstants.Form1040, "Earned income credit", 0m, reason);
            return;
        }

        decimal At(decimal income) => TableCredit(income, counted, input.FilingStatus, rules);

        var credit = At(earned);
        var note = $"EIC Table amount for earned income {StepHelpers.Money(earned)} with {counted} child(ren).";
        if (agi >= PhaseOutStart(counted, input.FilingStatus, rules))
        {
            var byAgi = At(agi);
            if (byAgi < credit)
            {
                credit = byAgi;
                note = $"EIC Table amount for adjusted gross income {StepHelpers.Money(agi)}, which is smaller than the amount for earned income, with {counted} child(ren).";
            }
        }

        if (credit > 0m && children.Take(eitc.MaxChildrenCounted).Any(c => c.CouldBeClaimedByOther))
            throw new RuleNotSupportedException(GateReasonConstants.EitcTieBreaker,
                "A child who could also be claimed by someone else needs the tie-breaker rules for the Earned Income Credit.");

        sheet.Set(LineIds.EarnedIncomeCredit, TaxFormConstants.Form1040, "Earned income credit", credit, note);
    }

    private static decimal PhaseOutStart(int children, FilingStatusConstants status, TaxYearRules rules)
        => rules.Eitc.ByChildren.First(c => c.Children == children).PhaseOutStart.For(status == FilingStatusConstants.MarriedFilingJointly ? FilingStatusConstants.MarriedFilingJointly : FilingStatusConstants.Single);

    /// <summary>The amount the published EIC Table shows for a worksheet amount: the credit at the middle of its row.</summary>
    public static decimal TableCredit(decimal income, int children, FilingStatusConstants status, TaxYearRules rules)
    {
        var eitc = rules.Eitc;
        var row = eitc.ByChildren.First(c => c.Children == Math.Min(children, eitc.MaxChildrenCounted));
        var start = PhaseOutStart(row.Children, status, rules);
        var rowFrom = Math.Floor(income / eitc.TableRowWidth) * eitc.TableRowWidth;
        var midpoint = rowFrom + eitc.TableRowWidth / 2m;
        // The IRS builds the table from the maximum credit rounded to whole dollars, and a row that contains the
        // earned income amount shows that maximum.
        var maxCredit = Math.Round(row.EarnedIncomeAmount * row.CreditRate, 0, MidpointRounding.AwayFromZero);
        var credit = rowFrom + eitc.TableRowWidth > row.EarnedIncomeAmount ? maxCredit : midpoint * row.CreditRate;
        if (rowFrom >= start)
            credit = Math.Min(credit, maxCredit) - (midpoint - start) * row.PhaseOutRate;
        return Math.Max(0m, Math.Round(credit, 0, MidpointRounding.AwayFromZero));
    }

    /// <summary>Positions in <see cref="ReturnInput.Dependents"/> of the children who qualify for the credit, in input order.</summary>
    public static IReadOnlyList<int> QualifyingChildIndexes(ReturnInput input, TaxYearRules rules)
        => Enumerable.Range(0, input.Dependents.Count).Where(i => IsQualifyingChild(input.Dependents[i], input, rules)).ToList();

    internal static bool IsQualifyingChild(DependentInput d, ReturnInput input, TaxYearRules rules)
    {
        var eitc = rules.Eitc;
        if (!Schedule8812Step.ChildRelationships.Contains(d.Relationship) || !d.HasWorkValidSsn || d.MonthsLivedWithFiler < eitc.MinMonthsLived)
            return false;
        if (d.IsPermanentlyDisabled)
            return true;

        var limit = d.IsFullTimeStudent ? eitc.StudentAgeLimit : eitc.ChildAgeLimit;
        var ageOk = d.DateOfBirth > new DateOnly(input.TaxYear - limit - 1, 12, 31);
        var oldestFiler = input.Filers.Min(f => f.DateOfBirth);
        return ageOk && d.DateOfBirth > oldestFiler;
    }

    private static bool MeetsChildlessRules(ReturnInput input, EarnedIncomeCreditRules eitc)
    {
        if (input.Filers.Any(f => f.CanBeClaimedAsDependent))
            return false;
        var youngest = new DateOnly(input.TaxYear - eitc.MinAgeWithoutChildren, 12, 31);
        var oldest = new DateOnly(input.TaxYear - eitc.MaxAgeWithoutChildren - 1, 12, 31);
        return input.Filers.Any(f => f.DateOfBirth <= youngest && f.DateOfBirth > oldest);
    }
}
