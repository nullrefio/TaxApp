using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Hand-worked: Earned Income Credit, Saver's Credit, IRA deduction and student loan interest, 2026 rules.</summary>
public class WaveDTests
{
    private const FilerRoleConstants P = FilerRoleConstants.Primary;
    private const FilerRoleConstants S = FilerRoleConstants.Spouse;

    private static ReturnWorksheet Single(decimal wages, int birthYear = 1990, params RetirementSavingInput[] savings)
        => ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer(birthYear: birthYear)], [W2(P, wages, 0m)])
            with { RetirementSavings = savings }, Rules2026);

    // ----- Earned Income Credit -----

    [Fact]
    public void Eitc_one_child_below_phase_out_is_the_maximum()
    {
        // Midpoint 20,025: min(20,025, 13,020) x 34% = 4,426.80 -> 4,427; below 23,890 so no phase-out.
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(P, 20000, 0)], [Child(2020)]), Rules2026);
        Assert.Equal(4427, sheet.Get(LineIds.EarnedIncomeCredit));
    }

    [Fact]
    public void Eitc_childless_filer_between_25_and_64()
    {
        // Midpoint 8,025 x 7.65% = 613.91 -> 614.
        Assert.Equal(614, Single(8000, birthYear: 1990).Get(LineIds.EarnedIncomeCredit));
        Assert.Equal(0, Single(8000, birthYear: 2002).Get(LineIds.EarnedIncomeCredit)); // 24 at year end
        Assert.Equal(0, Single(8000, birthYear: 1961).Get(LineIds.EarnedIncomeCredit)); // 65 at year end
    }

    [Fact]
    public void Eitc_childless_phase_out()
    {
        // 664 (8,680 x 7.65% = 664.02) less (12,025 - 10,860) x 7.65% = 89.12 -> 574.9 -> 575 at midpoint 12,025.
        Assert.Equal(575, Single(12000).Get(LineIds.EarnedIncomeCredit));
    }

    [Fact]
    public void Eitc_joint_uses_the_higher_phase_out_start()
    {
        // Two children, midpoint 40,025: 7,316 less (40,025 - 31,160) x 21.06% = 1,866.97 -> 5,449.
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(P), Filer(S)], [W2(P, 25000, 0), W2(S, 15000, 0)], [Child(2018), Child(2021)]), Rules2026);
        Assert.Equal(5449, sheet.Get(LineIds.EarnedIncomeCredit));
    }

    [Fact]
    public void Eitc_is_added_to_payments()
    {
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(P, 20000, 0)], [Child(2020)]), Rules2026);
        Assert.True(sheet.Get(LineIds.TotalPayments) >= 4427);
    }

    [Fact]
    public void Eitc_is_zero_with_too_much_investment_income()
    {
        var docs = new IncomeDocumentsInput([new(P, 13000, 0, 0, 0)], [], [], [], []);
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer()], [W2(P, 8000, 0)]) with { IncomeDocuments = docs }, Rules2026);
        Assert.Equal(0, sheet.Get(LineIds.EarnedIncomeCredit));
    }

    [Fact]
    public void Eitc_is_zero_when_a_filer_has_no_work_valid_ssn()
    {
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer() with { HasWorkValidSsn = false }], [W2(P, 8000, 0)]), Rules2026);
        Assert.Equal(0, sheet.Get(LineIds.EarnedIncomeCredit));
    }

    [Fact]
    public void Eitc_stops_when_the_child_could_be_claimed_by_someone_else()
    {
        var ex = Assert.Throws<RuleNotSupportedException>(() => ReturnCalculator.Calculate(
            Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(P, 20000, 0)], [Child(2020) with { CouldBeClaimedByOther = true }]), Rules2026));
        Assert.Equal(GateReasonConstants.EitcTieBreaker, ex.Reason);
    }

    [Fact]
    public void Eitc_counts_a_disabled_adult_child_and_a_student_under_24()
    {
        // Born 1990 and permanently disabled counts; the filer is born 1960, so the child is younger.
        var disabled = new DependentInput(new DateOnly(1990, 1, 1), DependentRelationshipConstants.Child, 12, true, IsPermanentlyDisabled: true);
        var student = new DependentInput(new DateOnly(2004, 1, 1), DependentRelationshipConstants.Child, 12, true, IsFullTimeStudent: true);
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.HeadOfHousehold, [Filer(birthYear: 1960)], [W2(P, 20000, 0)], [disabled, student]), Rules2026);
        Assert.Equal(2, sheet.Get(LineIds.EicQualifyingChildren));
        Assert.Equal(7316, sheet.Get(LineIds.EarnedIncomeCredit));
    }

    // ----- IRA deduction -----

    [Fact]
    public void Ira_not_covered_is_fully_deductible()
    {
        var sheet = Single(60000, 1990, new RetirementSavingInput(P, 7000, 0, 0));
        Assert.Equal(7000, sheet.Get(LineIds.IraDeduction));
        Assert.Equal(53000, sheet.Get(LineIds.AdjustedGrossIncome));
    }

    [Fact]
    public void Ira_catch_up_raises_the_limit_at_50()
    {
        var sheet = Single(60000, 1976, new RetirementSavingInput(P, 8600, 0, 0));
        Assert.Equal(8600, sheet.Get(LineIds.IraDeduction));
        Assert.Throws<RuleNotSupportedException>(() => Single(60000, 1990, new RetirementSavingInput(P, 8600, 0, 0)));
    }

    [Fact]
    public void Ira_covered_in_the_phase_out_is_limited_and_a_larger_contribution_stops()
    {
        var plan = W2(P, 85000, 0) with { IsRetirementPlan = true };
        ReturnInput Make(decimal contribution) => Return(FilingStatusConstants.Single, [Filer()], [plan])
            with { RetirementSavings = [new RetirementSavingInput(P, contribution, 0, 0)] };

        // Limit 7,500 x (91,000 - 85,000) / 10,000 = 4,500 (a multiple of 10 already).
        Assert.Equal(4000, ReturnCalculator.Calculate(Make(4000), Rules2026).Get(LineIds.IraDeduction));
        var ex = Assert.Throws<RuleNotSupportedException>(() => ReturnCalculator.Calculate(Make(5000), Rules2026));
        Assert.Equal(GateReasonConstants.IraContributionNotSupported, ex.Reason);
    }

    [Fact]
    public void Ira_reduced_limit_rounds_up_to_ten_and_has_a_floor_of_200()
    {
        // MAGI 90,500: 7,500 x 500 / 10,000 = 375 -> 380.
        var plan = W2(P, 90500, 0) with { IsRetirementPlan = true };
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer()], [plan])
            with { RetirementSavings = [new RetirementSavingInput(P, 380, 0, 0)] }, Rules2026);
        Assert.Equal(380, sheet.Get(LineIds.IraDeduction));

        // MAGI 90,990: 7,500 x 10 / 10,000 = 7.5 -> 10 -> raised to 200.
        var low = W2(P, 90990, 0) with { IsRetirementPlan = true };
        var sheet2 = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer()], [low])
            with { RetirementSavings = [new RetirementSavingInput(P, 200, 0, 0)] }, Rules2026);
        Assert.Equal(200, sheet2.Get(LineIds.IraDeduction));
    }

    [Fact]
    public void Ira_joint_spouse_of_covered_worker_uses_the_higher_range()
    {
        // The spouse is covered, the primary is not: the 242,000 range applies, and 200,000 is under it.
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.MarriedFilingJointly, [Filer(P), Filer(S)],
            [W2(P, 100000, 0), W2(S, 100000, 0) with { IsRetirementPlan = true }])
            with { RetirementSavings = [new RetirementSavingInput(P, 7500, 0, 0)] }, Rules2026);
        Assert.Equal(7500, sheet.Get(LineIds.IraDeduction));
    }

    [Fact]
    public void Ira_stops_with_social_security_and_for_roth_over_the_limit()
    {
        var docs = new IncomeDocumentsInput([], [], [new(P, 20000, 0)], [], []);
        var withSs = Return(FilingStatusConstants.Single, [Filer(birthYear: 1950)], [W2(P, 30000, 0)])
            with { IncomeDocuments = docs, RetirementSavings = [new RetirementSavingInput(P, 1000, 0, 0)] };
        Assert.Equal(GateReasonConstants.IraDeductionWithSocialSecurity,
            Assert.Throws<RuleNotSupportedException>(() => ReturnCalculator.Calculate(withSs, Rules2026)).Reason);

        Assert.Equal(GateReasonConstants.IraContributionNotSupported,
            Assert.Throws<RuleNotSupportedException>(() => Single(160000, 1990, new RetirementSavingInput(P, 0, 1000, 0))).Reason);
    }

    // ----- Student loan interest -----

    [Fact]
    public void Student_loan_interest_is_capped_and_phased_out()
    {
        ReturnWorksheet Run(decimal wages, decimal interest) => ReturnCalculator.Calculate(
            Return(FilingStatusConstants.Single, [Filer()], [W2(P, wages, 0)]) with { StudentLoanInterest = interest }, Rules2026);

        Assert.Equal(2500, Run(60000, 3000).Get(LineIds.StudentLoanInterestDeduction));
        // MAGI 90,000: ratio (90,000 - 85,000) / 15,000 = 0.333; 2,500 - 2,500 x 0.333 = 1,667.50, rounded to whole dollars.
        Assert.Equal(1668, Run(90000, 3000).Get(LineIds.StudentLoanInterestDeduction));
        Assert.Equal(0, Run(100000, 3000).Get(LineIds.StudentLoanInterestDeduction));
        Assert.Equal(1200, Run(60000, 1200).Get(LineIds.StudentLoanInterestDeduction));
    }

    [Fact]
    public void Student_loan_interest_is_not_allowed_to_someone_claimed_as_a_dependent()
    {
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer() with { CanBeClaimedAsDependent = true }], [W2(P, 20000, 0)])
            with { StudentLoanInterest = 1000 }, Rules2026);
        Assert.Equal(0, sheet.Get(LineIds.StudentLoanInterestDeduction));
    }

    // ----- Saver's Credit -----

    [Fact]
    public void Savers_credit_ten_percent_tier_reduces_total_tax()
    {
        // Wages 30,000, deductible IRA 2,000: AGI 28,000 is over 26,250 and under 40,250 -> 10% x 2,000 = 200.
        var sheet = Single(30000, 1990, new RetirementSavingInput(P, 2000, 0, 0));
        Assert.Equal(200, sheet.Get(LineIds.SaversCredit));
        Assert.Equal(sheet.Get(LineIds.Tax) - 200, sheet.Get(LineIds.TotalTax));
    }

    [Fact]
    public void Savers_credit_fifty_percent_is_limited_by_tax_and_counts_plan_deferrals()
    {
        // AGI 20,000 under 24,250 -> 50%. Deferrals 1,500 (code D) + Roth 500 = 2,000 -> 1,000 before the tax limit.
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer()],
            [W2(P, 20000, 0, new Box12Input(Box12CodeConstants.D, 1500))])
            with { RetirementSavings = [new RetirementSavingInput(P, 0, 500, 0)] }, Rules2026);
        Assert.Equal(2000, sheet.Get(LineIds.SaversCreditContributions));
        Assert.Equal(Math.Min(1000m, sheet.Get(LineIds.Tax)), sheet.Get(LineIds.SaversCredit));
    }

    [Fact]
    public void Savers_credit_is_reduced_by_recent_distributions_and_denied_to_students()
    {
        var withDistribution = Single(20000, 1990, new RetirementSavingInput(P, 0, 1000, 600));
        Assert.Equal(400, withDistribution.Get(LineIds.SaversCreditContributions));

        var student = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer() with { IsFullTimeStudent = true }], [W2(P, 20000, 0)])
            with { RetirementSavings = [new RetirementSavingInput(P, 0, 1000, 0)] }, Rules2026);
        Assert.Equal(0, student.Get(LineIds.SaversCredit));
    }

    [Fact]
    public void Savers_credit_comes_before_the_child_tax_credit()
    {
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(P, 36000, 0)], [Child(2020)])
            with { RetirementSavings = [new RetirementSavingInput(P, 0, 2000, 0)] }, Rules2026);
        var tax = sheet.Get(LineIds.Tax);
        var savers = sheet.Get(LineIds.SaversCredit);
        Assert.True(savers > 0);
        Assert.Equal(Math.Min(sheet.Get(LineIds.CreditAfterPhaseOut), tax - savers), sheet.Get(LineIds.NonrefundableCredit));
    }
}
