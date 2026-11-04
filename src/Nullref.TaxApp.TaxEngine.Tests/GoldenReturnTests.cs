using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>
/// End-to-end returns. The expected values were worked out by a separate script that re-implements
/// the plan's rules independently of the engine (not by the engine itself), but they have NOT yet
/// been checked by a second person against the IRS documents, which the plan requires before these
/// count as golden. Treat a failure as "the engine and the script disagree", and a pass as "they agree".
/// </summary>
public class GoldenReturnTests
{
    private static ReturnWorksheet Calculate(ReturnInput input) => ReturnCalculator.Calculate(input, Rules2026);

    private static void Expect(ReturnWorksheet sheet, decimal taxableIncome, decimal tax, decimal nonrefundable, decimal actc, decimal totalTax, decimal refund, decimal owed)
    {
        Assert.Equal(taxableIncome, sheet.Get(LineIds.TaxableIncome));
        Assert.Equal(tax, sheet.Get(LineIds.Tax));
        Assert.Equal(nonrefundable, sheet.Get(LineIds.NonrefundableCredits));
        Assert.Equal(actc, sheet.Get(LineIds.AdditionalChildTaxCredit));
        Assert.Equal(totalTax, sheet.Get(LineIds.TotalTax));
        Assert.Equal(refund, sheet.Get(LineIds.Refund));
        Assert.Equal(owed, sheet.Get(LineIds.AmountOwed));
    }

    [Fact]
    public void G1_Single_no_extras()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 50000, 5000)]));
        Assert.Equal(16100, sheet.Get(LineIds.StandardDeduction));
        Expect(sheet, 33900, 3823, 0, 0, 3823, 1177, 0);
    }

    [Fact]
    public void G2_Joint_two_children_credit_used_by_tax()
    {
        var sheet = Calculate(Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary), Filer(FilerRoleConstants.Spouse)],
            [W2(FilerRoleConstants.Primary, 60000, 5000), W2(FilerRoleConstants.Spouse, 45000, 4000)],
            [Child(2018), Child(2021)]));
        Expect(sheet, 72800, 8243, 4400, 0, 3843, 5157, 0);
    }

    [Fact]
    public void G3_Head_of_household_refundable_credit()
    {
        var sheet = Calculate(Return(FilingStatusConstants.HeadOfHousehold, [Filer()],
            [W2(FilerRoleConstants.Primary, 28000, 1500)], [Child(2022)]));
        // Earned Income Credit, one child: row midpoint 28,025; 13,020 x 34% = 4,427 (4,426.80) less (28,025 - 23,890) x 15.98% = 661 -> 3,766.
        Assert.Equal(3766, sheet.Get(LineIds.EarnedIncomeCredit));
        Expect(sheet, 3850, 388, 388, 1700, 0, 3200 + 3766, 0);
    }

    [Fact]
    public void G4_Single_senior_and_blind()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer(birthYear: 1958, blind: true)],
            [W2(FilerRoleConstants.Primary, 40000, 3000)]));
        Assert.Equal(20200, sheet.Get(LineIds.StandardDeduction));
        Assert.Equal(6000, sheet.Get(LineIds.SeniorDeduction));
        Expect(sheet, 13800, 1411, 0, 0, 1411, 1589, 0);
    }

    [Fact]
    public void G5_Tips_and_charitable()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer()],
            [W2WithOccupation(FilerRoleConstants.Primary, 60000, 6000, "001", new Box12Input(Box12CodeConstants.TP, 10000))],
            gifts: 600));
        Assert.Equal(10000, sheet.Get(LineIds.TipsDeduction));
        Assert.Equal(600, sheet.Get(LineIds.CharitableDeduction));
        Expect(sheet, 33300, 3751, 0, 0, 3751, 2249, 0);
    }

    [Fact]
    public void G6_Joint_high_income_credit_phase_out_uses_schedule()
    {
        var sheet = Calculate(Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary), Filer(FilerRoleConstants.Spouse)],
            [W2(FilerRoleConstants.Primary, 250000, 50000), W2(FilerRoleConstants.Spouse, 170000, 30000)],
            [Child(2015), Child(2019)]));
        Assert.Equal(3400, sheet.Get(LineIds.CreditAfterPhaseOut));
        Expect(sheet, 387800, 78268, 3400, 0, 74868, 5132, 0);
    }

    [Fact]
    public void G7_Overtime_phase_out_and_balance_due()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer()],
            [W2(FilerRoleConstants.Primary, 160000, 25000, new Box12Input(Box12CodeConstants.TT, 8000))]));
        Assert.Equal(7000, sheet.Get(LineIds.OvertimeDeduction));
        Expect(sheet, 136900, 25454, 0, 0, 25454, 0, 454);
    }

    [Fact]
    public void G8_Joint_both_seniors()
    {
        var sheet = Calculate(Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary, 1955), Filer(FilerRoleConstants.Spouse, 1956)],
            [W2(FilerRoleConstants.Primary, 60000, 5000), W2(FilerRoleConstants.Spouse, 40000, 4000)]));
        Assert.Equal(35500, sheet.Get(LineIds.StandardDeduction));
        Assert.Equal(12000, sheet.Get(LineIds.SeniorDeduction));
        Expect(sheet, 52500, 5807, 0, 0, 5807, 3193, 0);
    }

    [Fact]
    public void G9_No_wages()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 0, 0)]));
        Expect(sheet, 0, 0, 0, 0, 0, 0, 0);
    }

    [Fact]
    public void G10_Joint_three_children_payroll_tax_alternative()
    {
        var w2 = W2(FilerRoleConstants.Primary, 50000, 2000) with { Box4SocialSecurityTaxWithheld = 3100, Box5MedicareWages = 48276, Box6MedicareTaxWithheld = 700 };
        var sheet = Calculate(Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary), Filer(FilerRoleConstants.Spouse)],
            [w2, W2(FilerRoleConstants.Spouse, 0, 0)],
            [Child(2016), Child(2018), Child(2020)]));
        Assert.Equal(7125, sheet.Get(LineIds.AdditionalChildTaxCreditLimit));
        // Earned Income Credit, three children: midpoint 50,025; 8,230.50 less (50,025 - 31,160) x 21.06% = 3,973 -> 4,258.
        Assert.Equal(4258, sheet.Get(LineIds.EarnedIncomeCredit));
        Expect(sheet, 17800, 1783, 1783, 4817, 0, 6817 + 4258, 0);
    }

    private static FilerInput[] Couple() => [Filer(FilerRoleConstants.Primary), Filer(FilerRoleConstants.Spouse)];

    [Fact]
    public void G11_Single_just_under_100k_uses_tax_table()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 99999, 12000)]));
        Expect(sheet, 83899, 13165, 0, 0, 13165, 0, 1165);
    }

    [Fact]
    public void G12_Single_taxable_income_exactly_100k_uses_schedule()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 116100, 20000)]));
        Expect(sheet, 100000, 16712, 0, 0, 16712, 3288, 0);
    }

    [Fact]
    public void G13_Joint_other_dependent_credit()
    {
        var adultChild = new DependentInput(new DateOnly(2005, 3, 1), DependentRelationshipConstants.Child, 12, true);
        var sheet = Calculate(Return(FilingStatusConstants.MarriedFilingJointly, Couple(),
            [W2(FilerRoleConstants.Primary, 80000, 6000), W2(FilerRoleConstants.Spouse, 0, 0)], [adultChild]));
        Assert.Equal(500, sheet.Get(LineIds.NonrefundableCredit));
        Expect(sheet, 47800, 5243, 500, 0, 4743, 1257, 0);
    }

    [Fact]
    public void G14_Tips_deduction_capped_at_25000()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer()],
            [W2WithOccupation(FilerRoleConstants.Primary, 70000, 7000, "001", new Box12Input(Box12CodeConstants.TP, 30000))]));
        Assert.Equal(25000, sheet.Get(LineIds.TipsDeduction));
        Expect(sheet, 28900, 3223, 0, 0, 3223, 3777, 0);
    }

    [Fact]
    public void G15_Joint_overtime_deduction_capped_at_25000()
    {
        var sheet = Calculate(Return(FilingStatusConstants.MarriedFilingJointly, Couple(),
            [W2(FilerRoleConstants.Primary, 120000, 10000, new Box12Input(Box12CodeConstants.TT, 30000)), W2(FilerRoleConstants.Spouse, 0, 0)]));
        Assert.Equal(25000, sheet.Get(LineIds.OvertimeDeduction));
        Expect(sheet, 62800, 7043, 0, 0, 7043, 2957, 0);
    }

    [Fact]
    public void G16_Joint_charitable_gifts_capped_at_2000()
    {
        var sheet = Calculate(Return(FilingStatusConstants.MarriedFilingJointly, Couple(),
            [W2(FilerRoleConstants.Primary, 70000, 5000), W2(FilerRoleConstants.Spouse, 0, 0)], gifts: 5000));
        Assert.Equal(2000, sheet.Get(LineIds.CharitableDeduction));
        Expect(sheet, 35800, 3803, 0, 0, 3803, 1197, 0);
    }

    [Fact]
    public void G17_Single_senior_deduction_phases_out()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer(birthYear: 1958)],
            [W2(FilerRoleConstants.Primary, 100000, 12000)]));
        Assert.Equal(18150, sheet.Get(LineIds.StandardDeduction));
        Assert.Equal(4500, sheet.Get(LineIds.SeniorDeduction));
        Expect(sheet, 77350, 11735, 0, 0, 11735, 265, 0);
    }

    [Fact]
    public void G18_Head_of_household_two_children_partly_refundable()
    {
        var sheet = Calculate(Return(FilingStatusConstants.HeadOfHousehold, [Filer()],
            [W2(FilerRoleConstants.Primary, 45000, 3000)], [Child(2017), Child(2020)]));
        // Earned Income Credit, two children: midpoint 45,025; 7,316 less (45,025 - 23,890) x 21.06% = 4,451 -> 2,865.
        Assert.Equal(2865, sheet.Get(LineIds.EarnedIncomeCredit));
        Expect(sheet, 20850, 2151, 2151, 2249, 0, 5249 + 2865, 0);
    }

    [Fact]
    public void G19_Single_blind_under_65()
    {
        var sheet = Calculate(Return(FilingStatusConstants.Single, [Filer(blind: true)], [W2(FilerRoleConstants.Primary, 30000, 2000)]));
        Assert.Equal(18150, sheet.Get(LineIds.StandardDeduction));
        Expect(sheet, 11850, 1188, 0, 0, 1188, 812, 0);
    }

    [Fact]
    public void G20_Joint_four_children_refundable_limited_by_earned_income()
    {
        var sheet = Calculate(Return(FilingStatusConstants.MarriedFilingJointly, Couple(),
            [W2(FilerRoleConstants.Primary, 20000, 0), W2(FilerRoleConstants.Spouse, 0, 0)],
            [Child(2012), Child(2015), Child(2018), Child(2021)]));
        // Earned Income Credit: four children count as three; 18,290 x 45% = 8,230.50 -> 8,231, not yet phased out at 20,025.
        Assert.Equal(8231, sheet.Get(LineIds.EarnedIncomeCredit));
        Expect(sheet, 0, 0, 0, 2625, 0, 2625 + 8231, 0);
    }

    [Fact]
    public void G21_Single_long_term_gain_straddling_the_zero_percent_band()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 60000, 6000)]) with
        {
            IncomeDocuments = new IncomeDocumentsInput([], [], [], [], [], false, [new SaleInput(FilerRoleConstants.Primary, 10000, 4000, true, 0)]),
        };
        var sheet = Calculate(input);
        // Income 66,000, taxable 49,900 = 43,900 ordinary + 6,000 gain. Ordinary tax (row midpoint 43,925): 1,240 + 12% x 31,525 = 5,023.
        // The gain fills the 0% band up to 49,450 (5,550) and 450 is taxed at 15% = 67.5. Total 5,090.5 -> 5,091.
        Expect(sheet, 49900, 5091, 0, 0, 5091, 909, 0);
    }

    [Fact]
    public void G22_Single_capital_loss_limited_to_3000_with_carryover()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 40000, 3000)]) with
        {
            IncomeDocuments = new IncomeDocumentsInput([], [], [], [], [], false, [new SaleInput(FilerRoleConstants.Primary, 2000, 7000, false, 0)]),
            LongTermCapitalLossCarryover = 1000,
        };
        var sheet = Calculate(input);
        // Net loss 5,000 short + 1,000 long = 6,000; only 3,000 is deductible. Income 37,000, taxable 20,900.
        // Tax (row midpoint 20,925): 1,240 + 12% x 8,525 = 2,263.
        Expect(sheet, 20900, 2263, 0, 0, 2263, 737, 0);
    }

    [Fact]
    public void G23_Single_traditional_IRA_deduction()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 60000, 5000)]) with
        {
            RetirementSavings = [new RetirementSavingInput(FilerRoleConstants.Primary, 5000, 0, 0)],
        };
        var sheet = Calculate(input);
        // No workplace plan, so the 5,000 is fully deductible: AGI 55,000, taxable 38,900.
        // Tax (row midpoint 38,925): 1,240 + 12% x 26,525 = 4,423. AGI is above the Saver's Credit limit of 40,250.
        Expect(sheet, 38900, 4423, 0, 0, 4423, 577, 0);
    }

    [Fact]
    public void G24_Head_of_household_care_credit_and_child_tax_credit()
    {
        var input = Return(FilingStatusConstants.HeadOfHousehold, [Filer()],
            [W2(FilerRoleConstants.Primary, 60000, 6000)], [Child(2021) with { DependentCareExpenses = 3000 }]);
        var sheet = Calculate(input);
        // AGI 60,000: the rate fell from 50% to its 35% floor at 43,000 and the second step-down only starts above 75,000; 3,000 x 35% = 1,050.
        // Taxable 60,000 - 24,150 = 35,850; tax (row midpoint 35,875): 1,770 + 12% x 18,175 = 3,951. Child tax credit 2,200.
        // Total tax 3,951 - 1,050 - 2,200 = 701; refund 6,000 - 701 = 5,299. Earned Income Credit is 0 at 60,000.
        Assert.Equal(1050, sheet.Get(LineIds.DependentCareCredit));
        Expect(sheet, 35850, 3951, 2200, 0, 701, 5299, 0);
    }

    [Fact]
    public void G25_Single_savers_credit_limited_by_tax()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 20000, 1000)]) with
        {
            RetirementSavings = [new RetirementSavingInput(FilerRoleConstants.Primary, 0, 1000, 0)],
        };
        var sheet = Calculate(input);
        // AGI 20,000 is in the 50% tier (up to 24,250): 500, but tax on taxable 3,900 (row midpoint 3,925 x 10%) is only 393.
        Assert.Equal(393, sheet.Get(LineIds.Tax));
        Assert.Equal(393, sheet.Get(LineIds.SaversCredit));
        Assert.Equal(0, sheet.Get(LineIds.TotalTax));
        Assert.Equal(1000, sheet.Get(LineIds.Refund));
    }

    [Fact]
    public void G26_Single_HSA_with_payroll_deduction_and_a_partly_unqualified_withdrawal()
    {
        var months = Enumerable.Range(0, 12).Select(_ => HsaCoverageConstants.SelfOnly).ToList();
        var input = Return(FilingStatusConstants.Single, [Filer()],
            [W2(FilerRoleConstants.Primary, 60000, 6000, new Box12Input(Box12CodeConstants.W, 1000))]) with
        {
            HsaAccounts = [new HsaInput(FilerRoleConstants.Primary, months, 1000, 800, 500, 1m, false)],
        };
        var sheet = Calculate(input);
        // Limit 4,400, payroll 1,000 plus personal 1,000: both fit, so 1,000 is deducted. Withdrawals 800 less qualified expenses 500 = 300 taxable.
        // Income 60,300, AGI 59,300, taxable 43,200. Tax (row midpoint 43,225): 1,240 + 12% x 30,825 = 4,939. Extra 20% on 300 = 60. Total tax 4,999.
        Assert.Equal(1000, sheet.Get(LineIds.HsaDeduction));
        Expect(sheet, 43200, 4939, 0, 0, 4999, 1001, 0);
    }

    [Fact]
    public void G27_Single_retiree_with_Social_Security_pension_and_senior_deduction()
    {
        var input = Return(FilingStatusConstants.Single, [Filer(birthYear: 1955)], []) with
        {
            IncomeDocuments = new IncomeDocumentsInput([], [], [new SocialSecurityInput(FilerRoleConstants.Primary, 24000, 0)],
                [new RetirementDistributionInput(FilerRoleConstants.Primary, false, 30000, 30000, 2500, RetirementDistributionCodeConstants.Normal)], [], false),
        };
        var sheet = Calculate(input);
        // Provisional income = pension 30,000 + half the benefits 12,000 = 42,000.
        // 50% tier: 4,500 (half of 34,000 - 25,000); 85% above 34,000: 0.85 x 8,000 = 6,800; total 11,300, under the 85% cap of 20,400.
        // Income 30,000 + 11,300 = 41,300. Deductions: 16,100 + 2,050 (65 or older) + 6,000 (senior) = 24,150. Taxable 17,150.
        // Tax (row midpoint 17,175): 1,240 + 12% x 4,775 = 1,813. Refund 2,500 - 1,813 = 687.
        Assert.Equal(11300, sheet.Get(LineIds.TaxableSocialSecurity));
        Expect(sheet, 17150, 1813, 0, 0, 1813, 687, 0);
    }

    [Fact]
    public void G28_Joint_with_a_student_and_the_American_opportunity_credit()
    {
        var input = Return(FilingStatusConstants.MarriedFilingJointly, Couple(),
            [W2(FilerRoleConstants.Primary, 100000, 8000), W2(FilerRoleConstants.Spouse, 0, 0)],
            [Child(2007) with { Education = new EducationInput(4000, 0, true) }]);
        var sheet = Calculate(input);
        // AOTC: 2,000 + 25% x 2,000 = 2,500, 40% (1,000) refundable. Taxable 100,000 - 32,200 = 67,800.
        // Tax (row midpoint 67,825): 2,480 + 12% x 43,025 = 7,643. The 19-year-old student is not a child tax credit child, so the credit
        // for other dependents (500) applies. Total tax 7,643 - 1,500 (non-refundable AOTC) - 500 = 5,643; payments 8,000 + 1,000; refund 3,357.
        Assert.Equal(2500, sheet.Get(LineIds.EducationAotc));
        Assert.Equal(1000, sheet.Get(LineIds.EducationRefundableAotc));
        Expect(sheet, 67800, 7643, 500, 0, 5643, 3357, 0);
    }
}
