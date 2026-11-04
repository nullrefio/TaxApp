using Nullref.TaxApp.TaxEngine.Worksheet;
using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Hand-worked: 1099-INT, 1099-DIV, SSA-1099, 1099-R and 1099-G through the 2026 rules.</summary>
public class IncomeDocumentTests
{
    private const FilerRoleConstants P = FilerRoleConstants.Primary;

    private static IncomeDocumentsInput Docs(
        InterestInput[]? interest = null, DividendInput[]? dividends = null, SocialSecurityInput[]? ss = null,
        RetirementDistributionInput[]? retirement = null, UnemploymentInput[]? unemployment = null, bool foreign = false)
        => new(interest ?? [], dividends ?? [], ss ?? [], retirement ?? [], unemployment ?? [], foreign);

    private static ReturnWorksheet Single(decimal wages, IncomeDocumentsInput docs, int birthYear = 1990)
        => ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer(birthYear: birthYear)],
            wages > 0 ? [W2(P, wages, 0m)] : []) with { IncomeDocuments = docs }, Rules2026);

    [Fact]
    public void Interest_dividends_and_unemployment_add_to_income_and_withholding_is_a_payment()
    {
        var sheet = Single(50000, Docs(
            interest: [new(P, 400, 100, 0, 20)],
            dividends: [new(P, 600, 0, 0, 30)],
            unemployment: [new(P, 2000, 200)]));

        Assert.Equal(400, sheet.Get(LineIds.TaxableInterest));
        Assert.Equal(100, sheet.Get(LineIds.TaxExemptInterest));
        Assert.Equal(53000, sheet.Get(LineIds.TotalIncome)); // 50,000 + 400 + 600 + 2,000
        Assert.Equal(250, sheet.Get(LineIds.Withholding)); // 20 + 30 + 200
    }

    [Fact]
    public void Early_withdrawal_penalty_is_an_adjustment()
    {
        var sheet = Single(50000, Docs(interest: [new(P, 1000, 0, 75, 0)]));
        Assert.Equal(75, sheet.Get(LineIds.AdjustmentsToIncome));
        Assert.Equal(50925, sheet.Get(LineIds.AdjustedGrossIncome));
    }

    [Fact]
    public void Social_security_single_in_the_fifty_percent_tier()
    {
        // Pension 20,000 + interest 1,000 + benefits 24,000: half = 12,000; 12,000 + 21,000 = 33,000; 33,000 - 25,000 = 8,000
        // (under the 9,000 width), so taxable = 50% of 8,000 = 4,000.
        var sheet = Single(0, Docs(
            interest: [new(P, 1000, 0, 0, 0)],
            ss: [new(P, 24000, 0)],
            retirement: [new(P, false, 20000, 20000, 0, RetirementDistributionCodeConstants.Normal)]), birthYear: 1950);

        Assert.Equal(24000, sheet.Get(LineIds.SocialSecurityBenefits));
        Assert.Equal(4000, sheet.Get(LineIds.TaxableSocialSecurity));
        Assert.Equal(25000, sheet.Get(LineIds.TotalIncome));
    }

    [Fact]
    public void Social_security_joint_is_capped_at_eighty_five_percent()
    {
        // Wages 50,000, tax-exempt 2,000, benefits 30,000, joint. Line 5 = 15,000 + 50,000 + 2,000 = 67,000;
        // line 9 = 67,000 - 32,000 = 35,000; line 10 = 12,000; line 11 = 23,000; line 12 = 12,000; line 13 = 6,000;
        // line 14 = 6,000; line 15 = 19,550; line 16 = 25,550; line 17 = 25,500; taxable = 25,500.
        var input = Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(P, 1950), Filer(FilerRoleConstants.Spouse, 1950)], [W2(P, 50000, 0m)])
            with { IncomeDocuments = Docs(interest: [new(P, 0, 2000, 0, 0)], ss: [new(P, 30000, 0)]) };

        var sheet = ReturnCalculator.Calculate(input, Rules2026);

        Assert.Equal(25500, sheet.Get(LineIds.TaxableSocialSecurity));
        Assert.Equal(25500, sheet.Get(LineIds.SocialSecurityWorksheet(18)));
        Assert.Equal(75500, sheet.Get(LineIds.TotalIncome));
    }

    [Fact]
    public void Social_security_is_not_taxable_below_the_base_amount()
    {
        var sheet = Single(0, Docs(ss: [new(P, 15000, 0)], interest: [new(P, 5000, 0, 0, 0)]), birthYear: 1950);
        Assert.Equal(0, sheet.Get(LineIds.TaxableSocialSecurity)); // 7,500 + 5,000 = 12,500 < 25,000
    }

    [Fact]
    public void Qualified_dividends_are_taxed_at_zero_percent_where_income_is_low()
    {
        // Wages 60,000 + qualified dividends 5,000 = 65,000; less 16,100 = 48,900. Ordinary part 43,900 (table row
        // 43,900-43,950, midpoint 43,925: 1,240 + 12% x 31,525 = 5,023). Dividends sit under 49,450, so 0%.
        // Plain table tax on 48,900 would be 5,623.
        var sheet = Single(60000, Docs(dividends: [new(P, 5000, 5000, 0, 0)]));

        Assert.Equal(48900, sheet.Get(LineIds.TaxableIncome));
        Assert.Equal(5023, sheet.Get(LineIds.Tax));
        Assert.Equal(5023, sheet.Get(LineIds.CapitalGainWorksheet(25)));
    }

    [Fact]
    public void Capital_gain_distributions_straddle_the_zero_and_fifteen_percent_rates()
    {
        // Wages 40,000 + distributions 30,000 = 70,000; less 16,100 = 53,900. Ordinary 23,900 (row midpoint 23,925:
        // 1,240 + 12% x 11,525 = 2,623). 0% up to 49,450, so 25,550 at 0%; the other 4,450 at 15% = 667.50 -> 668.
        // Worksheet tax 668 + 2,623 = 3,291; plain tax on 53,900 (midpoint 53,925: 5,800 + 22% x 3,525 = 6,575.50) = 6,576.
        var sheet = Single(40000, Docs(dividends: [new(P, 0, 0, 30000, 0)]));

        Assert.Equal(53900, sheet.Get(LineIds.TaxableIncome));
        Assert.Equal(668, sheet.Get(LineIds.CapitalGainWorksheet(18)));
        Assert.Equal(3291, sheet.Get(LineIds.Tax));
    }

    [Fact]
    public void Retirement_distribution_codes_decide_what_is_taxable()
    {
        var sheet = Single(30000, Docs(retirement:
        [
            new(P, true, 10000, 10000, 1000, RetirementDistributionCodeConstants.EarlyNoException),
            new(P, true, 5000, 5000, 0, RetirementDistributionCodeConstants.Rollover),
            new(P, true, 4000, 0, 0, RetirementDistributionCodeConstants.QualifiedRoth),
            new(P, false, 8000, 6000, 0, RetirementDistributionCodeConstants.EarlyWithException),
        ]));

        Assert.Equal(19000, sheet.Get(LineIds.IraGross));
        Assert.Equal(10000, sheet.Get(LineIds.IraTaxable));
        Assert.Equal(6000, sheet.Get(LineIds.PensionTaxable));
        Assert.Equal(1000, sheet.Get(LineIds.EarlyDistributionTax)); // 10% of 10,000, code 1 only
        Assert.Equal(46000, sheet.Get(LineIds.TotalIncome));
        Assert.Equal(1000, sheet.Get(LineIds.Withholding));
    }

    [Fact]
    public void Early_distribution_tax_is_part_of_total_tax()
    {
        var without = Single(30000, Docs(retirement: [new(P, true, 10000, 10000, 0, RetirementDistributionCodeConstants.Normal)]));
        var with = Single(30000, Docs(retirement: [new(P, true, 10000, 10000, 0, RetirementDistributionCodeConstants.EarlyNoException)]));
        Assert.Equal(without.Get(LineIds.TotalTax) + 1000, with.Get(LineIds.TotalTax));
    }

    [Theory]
    [MemberData(nameof(Stops))]
    public void Unsupported_boxes_and_situations_stop_the_return(IncomeDocumentsInput docs, GateReasonConstants reason, int birthYear)
    {
        var ex = Assert.Throws<RuleNotSupportedException>(() => Single(60000, docs, birthYear));
        Assert.Equal(reason, ex.Reason);
    }

    public static TheoryData<IncomeDocumentsInput, GateReasonConstants, int> Stops() => new()
    {
        { Docs(dividends: [new(P, 100, 100, 0, 0, Section199ADividends: 50)]), GateReasonConstants.ReitDividends, 1990 },
        { Docs(dividends: [new(P, 100, 100, 0, 0, ForeignTaxPaid: 5)]), GateReasonConstants.ForeignTaxCredit, 1990 },
        { Docs(ss: [new(P, 10000, 0, true)]), GateReasonConstants.IncomeDocumentBox, 1950 },
        { Docs(foreign: true), GateReasonConstants.ForeignAccountOrTrust, 1990 },
    };

    [Fact]
    public void Net_investment_income_tax_threshold_stops_a_high_income_investor()
    {
        var ex = Assert.Throws<RuleNotSupportedException>(() => Single(250000, Docs(interest: [new(P, 500, 0, 0, 0)])));
        Assert.Equal(GateReasonConstants.InvestmentIncomeTax, ex.Reason);
    }

    [Fact]
    public void A_dependent_with_investment_income_over_the_limit_stops()
    {
        var input = Return(FilingStatusConstants.Single,
            [Filer() with { CanBeClaimedAsDependent = true }], [W2(P, 4000, 0m)])
            with { IncomeDocuments = Docs(interest: [new(P, 2800, 0, 0, 0)]) };
        var ex = Assert.Throws<RuleNotSupportedException>(() => ReturnCalculator.Calculate(input, Rules2026));
        Assert.Equal(GateReasonConstants.DependentInvestmentIncome, ex.Reason);
    }

    [Fact]
    public void Inconsistent_boxes_are_input_errors()
    {
        Assert.Throws<ReturnInputException>(() => Single(50000, Docs(dividends: [new(P, 100, 200, 0, 0)])));
        Assert.Throws<ReturnInputException>(() => Single(50000, Docs(retirement: [new(P, false, 100, 200, 0, RetirementDistributionCodeConstants.Normal)])));
        Assert.Throws<ReturnInputException>(() => Single(50000, Docs(interest: [new(FilerRoleConstants.Spouse, 100, 0, 0, 0)])));
    }
}
