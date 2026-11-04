using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Hand-worked: simple 1099-B sales reported straight to Schedule D (no Form 8949), the $3,000 loss limit and carryovers.</summary>
public class WaveFTests
{
    private const FilerRoleConstants P = FilerRoleConstants.Primary;

    private static ReturnWorksheet Run(decimal wages, SaleInput[] sales, decimal shortCarry = 0, decimal longCarry = 0)
        => ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer()], [W2(P, wages, 0)])
            with
            {
                IncomeDocuments = new IncomeDocumentsInput([], [], [], [], [], false, sales),
                ShortTermCapitalLossCarryover = shortCarry,
                LongTermCapitalLossCarryover = longCarry,
            }, Rules2026);

    private static SaleInput Long(decimal proceeds, decimal basis) => new(P, proceeds, basis, true, 0);
    private static SaleInput Short(decimal proceeds, decimal basis) => new(P, proceeds, basis, false, 0);

    [Fact]
    public void Long_term_gain_in_the_zero_percent_band_adds_no_tax()
    {
        // Gain 6,000 on wages 50,000: income 56,000, taxable 39,900, of which 33,900 is ordinary. The zero band runs to 49,450,
        // so all 6,000 is taxed at 0% and the tax equals the tax on 33,900 (3,823, as in a plain 50,000 return).
        var sheet = Run(50000, [Long(10000, 4000)]);
        Assert.Equal(56000, sheet.Get(LineIds.TotalIncome));
        Assert.Equal(6000, sheet.Get(LineIds.NetCapitalGain));
        Assert.Equal(39900, sheet.Get(LineIds.TaxableIncome));
        Assert.Equal(3823, sheet.Get(LineIds.Tax));
    }

    [Fact]
    public void Short_term_gain_is_taxed_as_ordinary_income()
    {
        var sheet = Run(50000, [Short(10000, 4000)]);
        var same = ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer()], [W2(P, 56000, 0)]), Rules2026);
        Assert.Equal(0, sheet.Get(LineIds.NetCapitalGain));
        Assert.Equal(same.Get(LineIds.Tax), sheet.Get(LineIds.Tax));
    }

    [Fact]
    public void A_net_loss_is_limited_to_3000_and_the_rest_carries_over()
    {
        // Long-term loss 8,000: deduct 3,000, carry 5,000 (long term).
        var sheet = Run(50000, [Long(2000, 10000)]);
        Assert.Equal(-3000, sheet.Get(LineIds.CapitalGainOrLoss));
        Assert.Equal(47000, sheet.Get(LineIds.TotalIncome));
        Assert.Equal(0, sheet.Get(LineIds.CapitalLossCarryoverShort));
        Assert.Equal(5000, sheet.Get(LineIds.CapitalLossCarryoverLong));
    }

    [Fact]
    public void Short_term_loss_offsets_a_long_term_gain_first()
    {
        // Short -5,000, long +2,000: net -3,000, fully deductible, nothing carried.
        var sheet = Run(50000, [Short(1000, 6000), Long(5000, 3000)]);
        Assert.Equal(-3000, sheet.Get(LineIds.CapitalGainOrLoss));
        Assert.Equal(0, sheet.Get(LineIds.CapitalLossCarryoverShort) + sheet.Get(LineIds.CapitalLossCarryoverLong));
        Assert.Equal(0, sheet.Get(LineIds.NetCapitalGain));
    }

    [Fact]
    public void Both_losses_use_the_deduction_on_the_short_term_loss_first()
    {
        // Short -4,000, long -2,000: net -6,000, deduct 3,000 against the short-term loss. Carry short 1,000 and long 2,000.
        var sheet = Run(50000, [Short(1000, 5000), Long(1000, 3000)]);
        Assert.Equal(1000, sheet.Get(LineIds.CapitalLossCarryoverShort));
        Assert.Equal(2000, sheet.Get(LineIds.CapitalLossCarryoverLong));
    }

    [Fact]
    public void A_carryover_offsets_this_years_gain()
    {
        // Short sale gain 1,000 less a 1,500 short-term carryover: -500.
        var sheet = Run(50000, [Short(2000, 1000)], shortCarry: 1500);
        Assert.Equal(-500, sheet.Get(LineIds.ScheduleD(7)));
        Assert.Equal(-500, sheet.Get(LineIds.CapitalGainOrLoss));
        Assert.Equal(0, sheet.Get(LineIds.CapitalLossCarryoverShort));
    }

    [Fact]
    public void A_loss_cannot_use_more_deduction_than_taxable_income_allows()
    {
        // Income 1,000 wages and a 3,000 loss: taxable income would be negative, so none of the deduction is used up
        // beyond what reduced taxable income; the unused part carries over. Wages 1,000 + loss line -3,000 = AGI 0.
        var sheet = Run(1000, [Long(0, 3000)]);
        Assert.Equal(3000, sheet.Get(LineIds.CapitalLossCarryoverLong));
    }

    [Fact]
    public void Sales_with_unreported_basis_or_adjustments_stop()
    {
        foreach (var sale in new[] { Long(5000, 3000) with { BasisReportedToIrs = false }, Long(5000, 3000) with { HasAdjustments = true } })
            Assert.Equal(GateReasonConstants.CapitalGainsNeedForm8949,
                Assert.Throws<RuleNotSupportedException>(() => Run(50000, [sale])).Reason);
    }

    [Fact]
    public void Sale_withholding_is_a_payment_and_gains_count_as_investment_income()
    {
        var sheet = Run(8000, [new SaleInput(P, 20000, 5000, true, 300)]);
        Assert.Equal(300, sheet.Get(LineIds.Withholding));
        Assert.Equal(15000, sheet.Get(LineIds.InvestmentIncome));
        Assert.Equal(0, sheet.Get(LineIds.EarnedIncomeCredit)); // investment income over the 12,200 limit
    }
}
