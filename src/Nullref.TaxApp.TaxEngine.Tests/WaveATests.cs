using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Hand-worked: dependent filers, educator expenses and estimated payments.</summary>
public class WaveATests
{
    private static Worksheet.ReturnWorksheet Run(FilerInput filer, decimal wages, decimal estimated = 0m)
        => ReturnCalculator.Calculate(
            Return(FilingStatusConstants.Single, [filer], [W2(FilerRoleConstants.Primary, wages, 0m)]) with { EstimatedPayments = estimated },
            Rules2026);

    [Theory]
    [InlineData(0, 1350)]       // no earnings: the minimum
    [InlineData(500, 1350)]     // 500 + 450 = 950, below the minimum
    [InlineData(4000, 4450)]    // 4,000 + 450
    [InlineData(15650, 16100)]  // 15,650 + 450 = 16,100: exactly the regular amount
    [InlineData(40000, 16100)]  // capped at the regular amount
    public void Dependent_standard_deduction(decimal wages, decimal expected)
    {
        var sheet = Run(Filer() with { CanBeClaimedAsDependent = true }, wages);
        Assert.Equal(expected, sheet.Get(LineIds.StandardDeduction));
    }

    [Fact]
    public void Dependent_who_is_blind_gets_the_extra_amount_on_top()
    {
        var sheet = Run(Filer(blind: true) with { CanBeClaimedAsDependent = true }, 4000);
        Assert.Equal(4450 + 2050, sheet.Get(LineIds.StandardDeduction));
    }

    [Fact]
    public void Dependent_filer_on_a_joint_return_stops()
    {
        var ex = Assert.Throws<RuleNotSupportedException>(() => ReturnCalculator.Calculate(
            Return(FilingStatusConstants.MarriedFilingJointly,
                [Filer(FilerRoleConstants.Primary) with { CanBeClaimedAsDependent = true }, Filer(FilerRoleConstants.Spouse)],
                [W2(FilerRoleConstants.Primary, 1000, 0)]), Rules2026));
        Assert.Equal(GateReasonConstants.ClaimableAsDependent, ex.Reason);
    }

    [Fact]
    public void Educator_expenses_reduce_agi_up_to_the_limit()
    {
        var sheet = Run(Filer() with { IsEligibleEducator = true, EducatorExpenses = 500 }, 60000);
        Assert.Equal(350, sheet.Get(LineIds.EducatorExpenses));
        Assert.Equal(59650, sheet.Get(LineIds.AdjustedGrossIncome));
        Assert.Equal(59650 - 16100, sheet.Get(LineIds.TaxableIncome));
    }

    [Fact]
    public void Educator_expenses_below_the_limit_are_taken_in_full()
        => Assert.Equal(120, Run(Filer() with { IsEligibleEducator = true, EducatorExpenses = 120 }, 60000).Get(LineIds.EducatorExpenses));

    [Fact]
    public void Expenses_without_educator_eligibility_are_ignored()
        => Assert.Equal(0, Run(Filer() with { EducatorExpenses = 300 }, 60000).Get(LineIds.EducatorExpenses));

    [Fact]
    public void Two_educators_on_a_joint_return_each_get_350()
    {
        var input = Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary) with { IsEligibleEducator = true, EducatorExpenses = 400 },
             Filer(FilerRoleConstants.Spouse) with { IsEligibleEducator = true, EducatorExpenses = 200 }],
            [W2(FilerRoleConstants.Primary, 80000, 0)]);
        Assert.Equal(550, ReturnCalculator.Calculate(input, Rules2026).Get(LineIds.EducatorExpenses));
    }

    [Fact]
    public void Estimated_payments_count_toward_the_refund()
    {
        var without = Run(Filer(), 60000);
        var with = Run(Filer(), 60000, estimated: 1000);
        Assert.Equal(1000, with.Get(LineIds.EstimatedPayments));
        Assert.Equal(without.Get(LineIds.TotalPayments) + 1000, with.Get(LineIds.TotalPayments));
        Assert.Equal(without.Get(LineIds.AmountOwed) - 1000, with.Get(LineIds.AmountOwed));
    }
}
