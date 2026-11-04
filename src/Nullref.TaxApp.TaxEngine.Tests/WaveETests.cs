using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Hand-worked: child and dependent care credit (Form 2441) and education credits (Form 8863), 2026 rules.</summary>
public class WaveETests
{
    private const FilerRoleConstants P = FilerRoleConstants.Primary;
    private const FilerRoleConstants S = FilerRoleConstants.Spouse;

    private static DependentInput Kid(int birthYear, decimal care, EducationInput? education = null)
        => Child(birthYear) with { DependentCareExpenses = care, Education = education };

    private static ReturnWorksheet HeadOfHousehold(decimal wages, params DependentInput[] kids)
        => ReturnCalculator.Calculate(Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(P, wages, 0)], kids), Rules2026);

    // ----- Child and dependent care credit -----

    [Fact]
    public void Care_credit_one_child_uses_the_three_thousand_limit()
    {
        // AGI 45,000: (45,000 - 15,000) / 2,000 = 15 steps, 50% - 15 = 35%. Expenses 4,000 capped at 3,000 -> 1,050.
        var sheet = HeadOfHousehold(45000, Kid(2021, 4000));
        Assert.Equal(35, sheet.Get(LineIds.DependentCareRate));
        Assert.Equal(3000, sheet.Get(LineIds.DependentCareExpenses));
        Assert.Equal(1050, sheet.Get(LineIds.DependentCareCredit));
    }

    [Fact]
    public void Care_credit_is_limited_by_the_tax()
    {
        // AGI 30,000: 8 steps, 42%, 3,000 x 42% = 1,260, but head of household tax on 5,850 is only 588.
        var sheet = HeadOfHousehold(30000, Kid(2021, 4000));
        Assert.Equal(42, sheet.Get(LineIds.DependentCareRate));
        Assert.Equal(588, sheet.Get(LineIds.Tax));
        Assert.Equal(588, sheet.Get(LineIds.DependentCareCredit));
    }

    [Fact]
    public void Care_credit_two_children_use_the_six_thousand_limit_and_the_second_step_down()
    {
        // AGI 100,000: first floor 35%; (100,000 - 75,000) / 2,000 = 12.5 -> 13 steps, 35% - 13 = 22%. 6,000 x 22% = 1,320.
        var sheet = HeadOfHousehold(100000, Kid(2019, 5000), Kid(2022, 2000));
        Assert.Equal(22, sheet.Get(LineIds.DependentCareRate));
        Assert.Equal(1320, sheet.Get(LineIds.DependentCareCredit));
    }

    [Fact]
    public void Care_credit_rate_floors()
    {
        // At 45,000 and at 60,000 the rate is 35%; far above the second threshold it stays at 20%.
        Assert.Equal(35, HeadOfHousehold(45000, Kid(2021, 3000)).Get(LineIds.DependentCareRate));
        Assert.Equal(35, HeadOfHousehold(75000, Kid(2021, 3000)).Get(LineIds.DependentCareRate));
        Assert.Equal(20, HeadOfHousehold(300000, Kid(2021, 3000)).Get(LineIds.DependentCareRate));
    }

    [Fact]
    public void Care_credit_joint_uses_the_four_thousand_step_over_150000()
    {
        // AGI 160,000: (160,000 - 150,000) / 4,000 = 2.5 -> 3 steps, 35% - 3 = 32%. 3,000 x 32% = 960.
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.MarriedFilingJointly, [Filer(P), Filer(S)],
            [W2(P, 80000, 0), W2(S, 80000, 0)], [Kid(2021, 3000)]), Rules2026);
        Assert.Equal(32, sheet.Get(LineIds.DependentCareRate));
        Assert.Equal(960, sheet.Get(LineIds.DependentCareCredit));
    }

    [Fact]
    public void Care_credit_is_limited_by_the_lower_earned_income()
    {
        // Spouse earns 2,000, so only 2,000 of the 3,000 counts. AGI 62,000 -> 35%. 2,000 x 35% = 700.
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.MarriedFilingJointly, [Filer(P), Filer(S)],
            [W2(P, 60000, 0), W2(S, 2000, 0)], [Kid(2021, 3000)]), Rules2026);
        Assert.Equal(2000, sheet.Get(LineIds.DependentCareExpenses));
        Assert.Equal(700, sheet.Get(LineIds.DependentCareCredit));
    }

    [Fact]
    public void Care_credit_needs_a_qualifying_person_and_earnings_from_both_spouses()
    {
        Assert.Equal(0, HeadOfHousehold(30000, Kid(2010, 3000)).Get(LineIds.DependentCareCredit)); // 16: too old
        var oneEarner = ReturnCalculator.Calculate(Return(FilingStatusConstants.MarriedFilingJointly, [Filer(P), Filer(S)],
            [W2(P, 60000, 0)], [Kid(2021, 3000)]), Rules2026);
        Assert.Equal(0, oneEarner.Get(LineIds.DependentCareCredit));
    }

    [Fact]
    public void Care_credit_stops_for_a_student_spouse_and_for_a_child_who_turned_13()
    {
        var student = Return(FilingStatusConstants.MarriedFilingJointly, [Filer(P), Filer(S) with { IsFullTimeStudent = true }],
            [W2(P, 60000, 0)], [Kid(2021, 3000)]);
        Assert.Equal(GateReasonConstants.DependentCareDeemedIncome,
            Assert.Throws<RuleNotSupportedException>(() => ReturnCalculator.Calculate(student, Rules2026)).Reason);

        Assert.Equal(GateReasonConstants.DependentCareTurnedThirteen,
            Assert.Throws<RuleNotSupportedException>(() => HeadOfHousehold(30000, Kid(2013, 1000))).Reason);
    }

    [Fact]
    public void Care_credit_reduces_total_tax_and_the_room_for_the_child_tax_credit()
    {
        var sheet = HeadOfHousehold(30000, Kid(2021, 3000));
        var care = sheet.Get(LineIds.DependentCareCredit);
        Assert.True(care > 0);
        Assert.Equal(Math.Min(sheet.Get(LineIds.CreditAfterPhaseOut), sheet.Get(LineIds.Tax) - care), sheet.Get(LineIds.NonrefundableCredit));
        Assert.Equal(Math.Max(0, sheet.Get(LineIds.Tax) - care - sheet.Get(LineIds.NonrefundableCredit)), sheet.Get(LineIds.TotalTax));
    }

    // ----- Education credits -----

    private static ReturnWorksheet JointWithStudent(decimal wages, EducationInput education)
        => ReturnCalculator.Calculate(Return(FilingStatusConstants.MarriedFilingJointly, [Filer(P, 1975), Filer(S, 1975)],
            [W2(P, wages, 0)], [Child(2007) with { Education = education }]), Rules2026);

    [Fact]
    public void Aotc_is_2500_with_forty_percent_refundable()
    {
        // 4,000 of expenses: 2,000 + 25% x 2,000 = 2,500. Refundable 40% = 1,000; the other 1,500 is used against tax.
        var sheet = JointWithStudent(100000, new EducationInput(4000, 0, true));
        Assert.Equal(2500, sheet.Get(LineIds.EducationAotc));
        Assert.Equal(1000, sheet.Get(LineIds.EducationRefundableAotc));
        Assert.Equal(1500, sheet.Get(LineIds.EducationNonrefundable));
        Assert.True(sheet.Get(LineIds.TotalPayments) >= 1000);
    }

    [Fact]
    public void Aotc_subtracts_tax_free_assistance_first()
    {
        // 5,000 paid less 3,500 grants = 1,500 -> 1,500 x 100%.
        Assert.Equal(1500, JointWithStudent(100000, new EducationInput(5000, 3500, true)).Get(LineIds.EducationAotc));
    }

    [Fact]
    public void Aotc_phases_out_over_the_joint_range()
    {
        // AGI 170,000 is halfway through 160,000-180,000: factor (180,000 - 170,000) / 20,000 = 0.500 -> 1,250.
        var sheet = JointWithStudent(170000, new EducationInput(4000, 0, true));
        Assert.Equal(1250, sheet.Get(LineIds.EducationAotc));
        Assert.Equal(500, sheet.Get(LineIds.EducationRefundableAotc));
        Assert.Equal(0, JointWithStudent(180000, new EducationInput(4000, 0, true)).Get(LineIds.EducationAotc));
    }

    [Fact]
    public void Lifetime_learning_credit_is_twenty_percent_of_up_to_ten_thousand()
    {
        var single = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single,
            [Filer(birthYear: 1985) with { Education = new EducationInput(6000, 0, false) }], [W2(P, 60000, 0)]), Rules2026);
        Assert.Equal(1200, single.Get(LineIds.EducationLlc));
        Assert.Equal(1200, single.Get(LineIds.EducationNonrefundable));
        Assert.Equal(0, single.Get(LineIds.EducationRefundableAotc));

        var big = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single,
            [Filer(birthYear: 1985) with { Education = new EducationInput(15000, 0, false) }], [W2(P, 60000, 0)]), Rules2026);
        Assert.Equal(2000, big.Get(LineIds.EducationLlc));
    }

    [Fact]
    public void Education_nonrefundable_part_is_limited_by_tax()
    {
        // Wages 20,000 single: tax is small, so the 60% part cannot exceed it; the refundable 40% is still paid.
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single,
            [Filer(birthYear: 1985) with { Education = new EducationInput(4000, 0, true) }], [W2(P, 20000, 0)]), Rules2026);
        Assert.Equal(2500, sheet.Get(LineIds.EducationAotc));
        Assert.Equal(1000, sheet.Get(LineIds.EducationRefundableAotc));
        Assert.Equal(Math.Min(1500, sheet.Get(LineIds.Tax)), sheet.Get(LineIds.EducationNonrefundable));
    }

    [Fact]
    public void Education_stops_for_a_young_single_student_and_is_skipped_for_a_claimed_dependent()
    {
        var young = Return(FilingStatusConstants.Single, [Filer(birthYear: 2006) with { Education = new EducationInput(4000, 0, true) }], [W2(P, 20000, 0)]);
        Assert.Equal(GateReasonConstants.EducationCreditStudentUnderTwentyFour,
            Assert.Throws<RuleNotSupportedException>(() => ReturnCalculator.Calculate(young, Rules2026)).Reason);

        var claimed = Return(FilingStatusConstants.Single,
            [Filer(birthYear: 2006) with { CanBeClaimedAsDependent = true, Education = new EducationInput(4000, 0, true) }], [W2(P, 20000, 0)]);
        Assert.Equal(0, ReturnCalculator.Calculate(claimed, Rules2026).Get(LineIds.EducationAotc));
    }

    [Fact]
    public void Savers_credit_is_limited_by_the_tax_left_after_other_credits()
    {
        var sheet = ReturnCalculator.Calculate(Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(P, 30000, 0)], [Kid(2021, 3000)])
            with { RetirementSavings = [new RetirementSavingInput(P, 0, 2000, 0)] }, Rules2026);
        var care = sheet.Get(LineIds.DependentCareCredit);
        Assert.Equal(Math.Min(sheet.Get(LineIds.SaversCreditBeforeLimit), sheet.Get(LineIds.Tax) - care), sheet.Get(LineIds.SaversCredit));
    }
}
