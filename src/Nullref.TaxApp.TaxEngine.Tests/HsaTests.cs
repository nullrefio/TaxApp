using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Hand-worked: Form 8889 limits, deduction and distributions.</summary>
public class HsaTests
{
    private static IReadOnlyList<HsaCoverageConstants> Year(HsaCoverageConstants coverage, int months = 12)
        => Enumerable.Range(0, 12).Select(m => m < months ? coverage : HsaCoverageConstants.None).ToList();

    private static HsaInput Hsa(FilerRoleConstants role, HsaCoverageConstants coverage, int months = 12, decimal personal = 0,
        decimal distributions = 0, decimal expenses = 0, decimal share = 1m, bool disabled = false)
        => new(role, Year(coverage, months), personal, distributions, expenses, share, disabled);

    private static Worksheet.ReturnWorksheet Single(decimal wages, HsaInput hsa, int birthYear = 1990, decimal codeW = 0)
        => ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer(birthYear: birthYear)],
            [W2(FilerRoleConstants.Primary, wages, 0m, codeW > 0 ? [new Box12Input(Box12CodeConstants.W, codeW)] : [])])
            with { HsaAccounts = [hsa] }, Rules2026);

    [Fact]
    public void Personal_contributions_are_deducted_up_to_the_limit_less_payroll_contributions()
    {
        // Limit 4,400; code W 2,000 already excluded from box 1; personal 500 -> deduction 500.
        var sheet = Single(60000, Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.SelfOnly, personal: 500), codeW: 2000);
        Assert.Equal(4400, sheet.Get(LineIds.Hsa(FilerRoleConstants.Primary, "Limit")));
        Assert.Equal(2000, sheet.Get(LineIds.Hsa(FilerRoleConstants.Primary, "Employer")));
        Assert.Equal(500, sheet.Get(LineIds.HsaDeduction));
        Assert.Equal(59500, sheet.Get(LineIds.AdjustedGrossIncome));
    }

    [Fact]
    public void Family_limit_with_catch_up_for_age_55()
    {
        // Born 1970 -> 56. 8,750 + 1,000 = 9,750. Code W 3,000 + personal 6,750 = exactly the limit.
        var sheet = Single(90000, Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.Family, personal: 6750), birthYear: 1970, codeW: 3000);
        Assert.Equal(9750, sheet.Get(LineIds.Hsa(FilerRoleConstants.Primary, "Limit")));
        Assert.Equal(6750, sheet.Get(LineIds.HsaDeduction));
    }

    [Fact]
    public void Contributions_over_the_limit_stop()
    {
        var ex = Assert.Throws<RuleNotSupportedException>(() =>
            Single(90000, Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.Family, personal: 6000), codeW: 3000));
        Assert.Equal(GateReasonConstants.HsaContributionOverLimit, ex.Reason);
    }

    [Fact]
    public void Partial_year_coverage_prorates_the_limit_and_the_catch_up()
    {
        // Six months self-only: 4,400 x 6/12 = 2,200; age 56 adds 1,000 x 6/12 = 500.
        var sheet = Single(60000, Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.SelfOnly, months: 6, personal: 2700), birthYear: 1970);
        Assert.Equal(2700, sheet.Get(LineIds.Hsa(FilerRoleConstants.Primary, "Limit")));
        Assert.Equal(2700, sheet.Get(LineIds.HsaDeduction));
    }

    [Fact]
    public void Contributions_with_no_covered_month_stop()
        => Assert.Throws<RuleNotSupportedException>(() =>
            Single(60000, Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.None, personal: 100)));

    [Fact]
    public void Spouses_split_the_family_limit()
    {
        // Both family, shares 60/40: 8,750 x 0.6 = 5,250 and 8,750 x 0.4 = 3,500.
        var input = Return(FilingStatusConstants.MarriedFilingJointly, [Filer(), Filer(FilerRoleConstants.Spouse)],
            [W2(FilerRoleConstants.Primary, 120000, 0m), W2(FilerRoleConstants.Spouse, 40000, 0m)]) with
        {
            HsaAccounts =
            [
                Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.Family, personal: 5250, share: 0.6m),
                Hsa(FilerRoleConstants.Spouse, HsaCoverageConstants.Family, personal: 3500, share: 0.4m),
            ],
        };
        var sheet = ReturnCalculator.Calculate(input, Rules2026);
        Assert.Equal(5250, sheet.Get(LineIds.Hsa(FilerRoleConstants.Primary, "Limit")));
        Assert.Equal(3500, sheet.Get(LineIds.Hsa(FilerRoleConstants.Spouse, "Limit")));
        Assert.Equal(8750, sheet.Get(LineIds.HsaDeduction));
    }

    [Fact]
    public void Spouse_family_coverage_makes_a_self_only_spouse_share_the_family_limit()
    {
        var input = Return(FilingStatusConstants.MarriedFilingJointly, [Filer(), Filer(FilerRoleConstants.Spouse)],
            [W2(FilerRoleConstants.Primary, 120000, 0m), W2(FilerRoleConstants.Spouse, 40000, 0m)]) with
        {
            HsaAccounts =
            [
                Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.Family, share: 0.5m),
                Hsa(FilerRoleConstants.Spouse, HsaCoverageConstants.SelfOnly, share: 0.5m),
            ],
        };
        var sheet = ReturnCalculator.Calculate(input, Rules2026);
        Assert.Equal(4375, sheet.Get(LineIds.Hsa(FilerRoleConstants.Spouse, "Limit")));
    }

    [Fact]
    public void Shares_must_add_up_to_one()
    {
        var input = Return(FilingStatusConstants.MarriedFilingJointly, [Filer(), Filer(FilerRoleConstants.Spouse)],
            [W2(FilerRoleConstants.Primary, 120000, 0m)]) with
        {
            HsaAccounts =
            [
                Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.Family, share: 0.6m),
                Hsa(FilerRoleConstants.Spouse, HsaCoverageConstants.Family, share: 0.6m),
            ],
        };
        Assert.Throws<ReturnInputException>(() => ReturnCalculator.Calculate(input, Rules2026));
    }

    [Fact]
    public void Unspent_distributions_are_taxable_with_a_twenty_percent_additional_tax()
    {
        // 3,000 out, 2,000 on medical expenses: 1,000 taxable, 200 additional tax (age 36).
        var sheet = Single(60000, Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.SelfOnly, distributions: 3000, expenses: 2000));
        Assert.Equal(1000, sheet.Get(LineIds.HsaTaxableDistributions));
        Assert.Equal(200, sheet.Get(LineIds.HsaAdditionalTax));
        Assert.Equal(61000, sheet.Get(LineIds.TotalIncome));
        Assert.Equal(sheet.Get(LineIds.Tax) + 200, sheet.Get(LineIds.TotalTax));
    }

    [Theory]
    [InlineData(1960, false)] // 66
    [InlineData(1990, true)]  // disabled
    public void No_additional_tax_at_65_or_when_disabled(int birthYear, bool disabled)
    {
        var sheet = Single(60000, Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.None, distributions: 1000, disabled: disabled), birthYear);
        Assert.Equal(1000, sheet.Get(LineIds.HsaTaxableDistributions));
        Assert.Equal(0, sheet.Get(LineIds.HsaAdditionalTax));
    }

    [Fact]
    public void Qualified_expenses_cover_the_whole_distribution()
    {
        var sheet = Single(60000, Hsa(FilerRoleConstants.Primary, HsaCoverageConstants.SelfOnly, distributions: 1500, expenses: 2500));
        Assert.Equal(0, sheet.Get(LineIds.HsaTaxableDistributions));
        Assert.Equal(0, sheet.Get(LineIds.HsaAdditionalTax));
    }

    [Fact]
    public void Code_W_without_hsa_details_is_refused()
        => Assert.Throws<ReturnInputException>(() => ReturnCalculator.Calculate(
            Return(FilingStatusConstants.Single, [Filer()],
                [W2(FilerRoleConstants.Primary, 60000, 0m, new Box12Input(Box12CodeConstants.W, 1000))]), Rules2026));

    [Fact]
    public void Coverage_needs_twelve_months()
        => Assert.Throws<ReturnInputException>(() => ReturnCalculator.Calculate(
            Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 60000, 0m)]) with
            {
                HsaAccounts = [new HsaInput(FilerRoleConstants.Primary, [HsaCoverageConstants.SelfOnly], 0, 0, 0, 1m, false)],
            }, Rules2026));
}
