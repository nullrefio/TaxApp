using Nullref.TaxApp.TaxEngine.Rules;
using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>Hand-worked: Additional Medicare Tax (Form 8959), excess Social Security (Schedule 3) and the box 12 allow-list.</summary>
public class PayrollTaxTests
{
    private static W2Input Job(FilerRoleConstants role, decimal wages, decimal box4, decimal box6, params Box12Input[] box12)
        => W2(role, wages, 0m, box12) with { Box4SocialSecurityTaxWithheld = box4, Box5MedicareWages = wages, Box6MedicareTaxWithheld = box6 };

    private static Worksheet.ReturnWorksheet Single(params W2Input[] w2s)
        => ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer()], w2s), Rules2026);

    [Fact]
    public void Under_the_threshold_there_is_no_additional_medicare_tax()
    {
        // 150,000 x 1.45% = 2,175 withheld, nothing extra.
        var sheet = Single(Job(FilerRoleConstants.Primary, 150000, 9300, 2175));
        Assert.Equal(0, sheet.Get(LineIds.AdditionalMedicareTax));
        Assert.Equal(0, sheet.Get(LineIds.AdditionalMedicareTaxWithheld));
    }

    [Fact]
    public void One_job_over_200000_is_taxed_and_withheld_so_the_two_lines_match()
    {
        // 250,000: 0.9% x 50,000 = 450 owed; employer withheld 3,625 + 450 = 4,075 in box 6.
        var sheet = Single(Job(FilerRoleConstants.Primary, 250000, 11439, 4075));
        Assert.Equal(200000, sheet.Get(LineIds.MedicareThreshold));
        Assert.Equal(50000, sheet.Get(LineIds.MedicareWagesOverThreshold));
        Assert.Equal(450, sheet.Get(LineIds.AdditionalMedicareTax));
        Assert.Equal(3625, sheet.Get(LineIds.RegularMedicareTax));
        Assert.Equal(450, sheet.Get(LineIds.AdditionalMedicareTaxWithheld));
        Assert.Equal(450, sheet.Get(LineIds.AdditionalMedicareWithholding));
        Assert.Equal(sheet.Get(LineIds.Tax) + 450, sheet.Get(LineIds.TotalTax));
    }

    [Fact]
    public void Two_jobs_under_200000_each_owe_tax_the_employers_did_not_withhold()
    {
        // 300,000 combined: 0.9% x 100,000 = 900 owed; each employer withheld only 1.45% x 150,000 = 2,175.
        var sheet = Single(Job(FilerRoleConstants.Primary, 150000, 9300, 2175), Job(FilerRoleConstants.Primary, 150000, 9300, 2175));
        Assert.Equal(900, sheet.Get(LineIds.AdditionalMedicareTax));
        Assert.Equal(0, sheet.Get(LineIds.AdditionalMedicareTaxWithheld));
        Assert.Equal(sheet.Get(LineIds.Tax) + 900, sheet.Get(LineIds.TotalTax));
    }

    [Fact]
    public void Joint_threshold_is_250000()
    {
        // 240,000 + 240,000 = 480,000; over 250,000 by 230,000; 0.9% = 2,070.
        var input = Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary), Filer(FilerRoleConstants.Spouse)],
            [Job(FilerRoleConstants.Primary, 240000, 11439, 3480 + 360), Job(FilerRoleConstants.Spouse, 240000, 11439, 3480 + 360)]);
        var sheet = ReturnCalculator.Calculate(input, Rules2026);
        Assert.Equal(250000, sheet.Get(LineIds.MedicareThreshold));
        Assert.Equal(2070, sheet.Get(LineIds.AdditionalMedicareTax));
        Assert.Equal(720, sheet.Get(LineIds.AdditionalMedicareTaxWithheld)); // 7,680 withheld - 6,960 regular
    }

    [Fact]
    public void Excess_social_security_is_credited_for_a_person_with_two_employers()
    {
        // Max tax 184,500 x 6.2% = 11,439. Two jobs withheld 6,200 each = 12,400; excess 961.
        var sheet = Single(Job(FilerRoleConstants.Primary, 100000, 6200, 1450), Job(FilerRoleConstants.Primary, 100000, 6200, 1450));
        Assert.Equal(961, sheet.Get(LineIds.ExcessSocialSecurity));
        Assert.Equal(961, sheet.Get(LineIds.ExcessSocialSecurityCredit));
        Assert.True(sheet.Get(LineIds.TotalPayments) >= 961);
    }

    [Fact]
    public void Excess_social_security_is_per_person_on_a_joint_return()
    {
        // Each spouse has one job at 6,200 and the other spouse's jobs do not combine with theirs: no credit.
        var input = Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary), Filer(FilerRoleConstants.Spouse)],
            [Job(FilerRoleConstants.Primary, 100000, 6200, 1450), Job(FilerRoleConstants.Spouse, 100000, 6200, 1450)]);
        Assert.Equal(0, ReturnCalculator.Calculate(input, Rules2026).Get(LineIds.ExcessSocialSecurity));
    }

    [Fact]
    public void One_employer_over_the_maximum_is_not_a_credit()
    {
        var sheet = Single(Job(FilerRoleConstants.Primary, 190000, 12000, 2755));
        var line = sheet.Lines.Single(l => l.LineId == LineIds.ExcessSocialSecurity);
        Assert.Equal(0, line.Amount);
        Assert.Contains("correct", line.Explanation);
    }

    [Theory]
    [InlineData(Box12CodeConstants.D)]
    [InlineData(Box12CodeConstants.AA)]
    [InlineData(Box12CodeConstants.DD)]
    [InlineData(Box12CodeConstants.G)]
    public void Common_box_12_codes_are_allowed(Box12CodeConstants code)
    {
        var sheet = Single(Job(FilerRoleConstants.Primary, 60000, 3720, 870, new Box12Input(code, 5000)));
        Assert.Equal(60000, sheet.Get(LineIds.Wages));
    }

    [Theory]
    [InlineData(Box12CodeConstants.A)]
    [InlineData(Box12CodeConstants.B)]
    [InlineData(Box12CodeConstants.M)]
    [InlineData(Box12CodeConstants.N)]
    [InlineData(Box12CodeConstants.W)]
    public void Box_12_codes_that_need_other_forms_still_stop(Box12CodeConstants code)
    {
        var ex = Assert.Throws<RuleNotSupportedException>(() =>
            Single(Job(FilerRoleConstants.Primary, 60000, 3720, 870, new Box12Input(code, 100))));
        Assert.Equal(GateReasonConstants.Box12CodeNotAllowed, ex.Reason);
    }

    [Fact]
    public void A_w2_for_a_filer_who_is_not_on_the_return_is_refused()
        => Assert.Throws<ReturnInputException>(() => Single(Job(FilerRoleConstants.Spouse, 50000, 3100, 725)));

    [Fact]
    public void Medicare_tax_without_medicare_wages_is_refused()
        => Assert.Throws<ReturnInputException>(() =>
            Single(W2(FilerRoleConstants.Primary, 50000, 0m) with { Box6MedicareTaxWithheld = 725 }));

    [Fact]
    public void Rules_file_with_an_unknown_box_12_code_is_invalid()
    {
        var rules = TaxYearRulesProvider.Parse(System.Text.Json.JsonSerializer.Serialize(Rules2026));
        rules.Box12.AllowedCodes.Add("ZZ");
        Assert.Contains(TaxYearRulesValidator.Validate(rules), p => p.Contains("ZZ"));
    }

    [Fact]
    public void Rules_file_must_cite_a_source_for_payroll_tax()
    {
        var rules = TaxYearRulesProvider.Parse(System.Text.Json.JsonSerializer.Serialize(Rules2026));
        rules.PayrollTax.Source = "";
        Assert.Contains(TaxYearRulesValidator.Validate(rules), p => p.Contains("payrollTax.source"));
    }
}
