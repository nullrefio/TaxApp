using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Qualifying surviving spouse: joint tax rates and standard deduction, unmarried everything else.</summary>
public class SurvivingSpouseTests
{
    private static ReturnInput Widow(decimal wages, int? deathYear = 2025, params DependentInput[] dependents)
        => Return(FilingStatusConstants.QualifyingSurvivingSpouse, [Filer()], [W2(FilerRoleConstants.Primary, wages, 0m)],
            dependents.Length == 0 ? [Child(2018)] : dependents) with { SpouseYearOfDeath = deathYear };

    [Fact]
    public void Uses_the_joint_standard_deduction_and_tax_rates()
    {
        // 80,000 - 32,200 = 47,800 taxable. Joint: 10% x 24,800 + 12% x 23,000 = 2,480 + 2,760 = 5,240.
        // Tax Table row 47,800 to under 47,850, midpoint 47,825: 2,480 + 12% x 23,025 = 5,243.
        var sheet = ReturnCalculator.Calculate(Widow(80000), Rules2026);
        Assert.Equal(32200, sheet.Get(LineIds.StandardDeduction));
        Assert.Equal(47800, sheet.Get(LineIds.TaxableIncome));
        Assert.Equal(5243, sheet.Get(LineIds.Tax));
    }

    [Fact]
    public void Matches_a_joint_return_on_the_same_income_for_tax()
    {
        var joint = ReturnCalculator.Calculate(
            Return(FilingStatusConstants.MarriedFilingJointly, [Filer(), Filer(FilerRoleConstants.Spouse)],
                [W2(FilerRoleConstants.Primary, 80000, 0m)], [Child(2018)]), Rules2026);
        var widow = ReturnCalculator.Calculate(Widow(80000), Rules2026);
        Assert.Equal(joint.Get(LineIds.Tax), widow.Get(LineIds.Tax));
    }

    [Fact]
    public void Additional_standard_deduction_uses_the_married_amount()
    {
        // IRC 63(f)(3): the higher amount is only for someone who is neither married nor a surviving spouse.
        // Born 1950: age 65 or older. Add-on is 1,650 (married and surviving spouse), not 2,050 (unmarried).
        var input = Widow(50000) with { Filers = [Filer(birthYear: 1950)] };
        Assert.Equal(32200 + 1650, ReturnCalculator.Calculate(input, Rules2026).Get(LineIds.StandardDeduction));
    }

    [Fact]
    public void Additional_standard_deduction_for_2025_is_1600_for_a_surviving_spouse()
    {
        var input = (Widow(50000, 2024) with { Filers = [Filer(birthYear: 1950)] }) with { TaxYear = 2025 };
        Assert.Equal(31500 + 1600, ReturnCalculator.Calculate(input, Rules2025Tests.Rules2025).Get(LineIds.StandardDeduction));
    }

    [Fact]
    public void Child_tax_credit_phases_out_at_200000_like_an_unmarried_filer()
    {
        // 250,000 wages: AGI over 200,000 by 50,000 -> 50 x 50 = 2,500 reduction of the 2,200 credit: nothing left.
        var sheet = ReturnCalculator.Calculate(Widow(250000), Rules2026);
        Assert.Equal(0, sheet.Get(LineIds.NonrefundableCredit));
    }

    [Fact]
    public void Additional_medicare_threshold_is_200000()
    {
        var input = Widow(250000) with { W2s = [W2(FilerRoleConstants.Primary, 250000, 0m) with { Box5MedicareWages = 250000, Box6MedicareTaxWithheld = 4075 }] };
        Assert.Equal(200000, ReturnCalculator.Calculate(input, Rules2026).Get(LineIds.MedicareThreshold));
    }

    [Theory]
    [InlineData(2023)]
    [InlineData(2026)]
    [InlineData(null)]
    public void Spouse_must_have_died_in_one_of_the_two_previous_years(int? year)
        => Assert.Throws<ReturnInputException>(() => ReturnCalculator.Calculate(Widow(50000, year), Rules2026));

    [Theory]
    [InlineData(2024)]
    [InlineData(2025)]
    public void Death_in_either_previous_year_is_accepted(int year)
        => Assert.Equal(32200, ReturnCalculator.Calculate(Widow(50000, year), Rules2026).Get(LineIds.StandardDeduction));

    [Fact]
    public void Needs_a_dependent_child()
        => Assert.Throws<ReturnInputException>(() => ReturnCalculator.Calculate(
            Widow(50000, 2025, new DependentInput(new DateOnly(1960, 1, 1), DependentRelationshipConstants.Parent, 12, true)), Rules2026));
}
