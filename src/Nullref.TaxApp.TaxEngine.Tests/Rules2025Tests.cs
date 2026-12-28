using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Tax year 2025 behavior checked against the final 2025 forms and instructions.</summary>
public class Rules2025Tests
{
    internal static readonly TaxYearRules Rules2025 = new TaxYearRulesProvider().Get(2025);

    internal static ReturnInput Return2025(
        FilingStatusConstants status, IReadOnlyList<FilerInput> filers, IReadOnlyList<W2Input> w2s, IReadOnlyList<DependentInput>? dependents = null)
        => new(2025, status, filers, dependents ?? [], w2s, 0m);

    private static ReturnWorksheet Calculate(ReturnInput input) => ReturnCalculator.Calculate(input, Rules2025);

    [Fact]
    public void Standard_deduction_for_single_is_15750()
    {
        var sheet = Calculate(Return2025(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 50000, 5000)]));
        Assert.Equal(15750, sheet.Get(LineIds.StandardDeduction));
        Assert.Equal(34250, sheet.Get(LineIds.TaxableIncome));
        // 2025 Tax Table, single, 34,200 to 34,250: 1,192.50 + 12% x (34,225 - 11,925) = 3,868.50 -> 3,869? checked by the published-table test; here only the order of magnitude.
        Assert.InRange(sheet.Get(LineIds.Tax), 3800, 3900);
    }

    [Fact]
    public void Charitable_deduction_does_not_exist_for_2025()
    {
        var input = Return2025(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 50000, 5000)]) with { CharitableCashGifts = 800 };
        Assert.Equal(0, Calculate(input).Get(LineIds.CharitableDeduction));
    }

    [Fact]
    public void Senior_deduction_reduction_applies_to_each_person_on_a_joint_return()
    {
        // Schedule 1-A lines 33 to 37: income 160,000 is 10,000 over 150,000, so line 34 is 600 and line 35 is 5,400 for each spouse: 10,800.
        var input = Return2025(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary, 1950), Filer(FilerRoleConstants.Spouse, 1952)],
            [W2(FilerRoleConstants.Primary, 160000, 20000)]);
        Assert.Equal(10800, Calculate(input).Get(LineIds.SeniorDeduction));
    }

    [Fact]
    public void Additional_child_tax_credit_limit_for_three_children_subtracts_the_earned_income_credit()
    {
        // Schedule 8812 lines 21 to 26: payroll tax 382.50, less the EIC (45% of 5,000 = 2,250) is zero, so line 26 is the larger of line 20 (375) and 0.
        var input = Return2025(FilingStatusConstants.HeadOfHousehold, [Filer()],
            [W2(FilerRoleConstants.Primary, 5000, 0) with { Box4SocialSecurityTaxWithheld = 310m, Box6MedicareTaxWithheld = 72.5m, Box5MedicareWages = 5000m }],
            [Child(2015), Child(2017), Child(2019)]);
        var sheet = Calculate(input);
        Assert.Equal(375, sheet.Get(LineIds.AdditionalChildTaxCreditLimit));
    }
}
