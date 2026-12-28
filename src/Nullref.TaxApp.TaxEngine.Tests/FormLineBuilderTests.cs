using Nullref.TaxApp.TaxEngine.Printing;
using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

public class FormLineBuilderTests
{
    private static IReadOnlyList<PrintedForm> Print(ReturnInput input)
        => FormLineBuilder.Build(input, ReturnCalculator.Calculate(input, Rules2025Tests.Rules2025).Lines, Rules2025Tests.Rules2025);

    private static ReturnInput Simple(decimal wages, decimal withheld)
        => Rules2025Tests.Return2025(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, wages, withheld)]);

    [Fact]
    public void Simple_wage_return_prints_a_1040_that_agrees_with_the_engine()
    {
        var input = Simple(50000, 5000);
        var sheet = ReturnCalculator.Calculate(input, Rules2025Tests.Rules2025);
        var forms = Print(input);
        var f = Assert.Single(forms);
        Assert.Equal(TaxFormConstants.Form1040, f.Form);
        Assert.Equal("50000", f.Text["L1a"]);
        Assert.Equal("15750", f.Text["L12e"]);
        Assert.Equal("34250", f.Text["L15"]);
        Assert.Equal(sheet.Get(LineIds.Tax).ToString("0"), f.Text["L16"]);
        Assert.Equal(sheet.Get(LineIds.TotalTax).ToString("0"), f.Text["L24"]);
        Assert.Equal("5000", f.Text["L25a"]);
        Assert.Equal("5000", f.Text["L33"]);
        Assert.Equal(sheet.Get(LineIds.Refund).ToString("0"), f.Text["L34"]);
        Assert.Contains("C.DigitalAssets.No", f.Checked);
    }

    [Fact]
    public void Owing_return_prints_amount_owed()
    {
        var input = Simple(80000, 1000);
        var sheet = ReturnCalculator.Calculate(input, Rules2025Tests.Rules2025);
        var f = Print(input)[0];
        Assert.True(sheet.Get(LineIds.AmountOwed) > 0);
        Assert.Equal(sheet.Get(LineIds.AmountOwed).ToString("0"), f.Text["L37"]);
        Assert.False(f.Text.ContainsKey("L34"));
    }

    [Fact]
    public void Total_payments_line_is_the_sum_of_the_printed_payment_lines()
    {
        var input = Rules2025Tests.Return2025(FilingStatusConstants.HeadOfHousehold, [Filer()],
            [W2(FilerRoleConstants.Primary, 70000, 1000)], [Child(2015)]);
        var f = Print(input).First(x => x.Form == TaxFormConstants.Form1040);
        decimal N(string k) => f.Text.TryGetValue(k, out var v) ? decimal.Parse(v) : 0m;
        Assert.Equal(N("L25d") + N("L26") + N("L32"), N("L33"));
        Assert.Equal(N("L32"), N("L27a") + N("L28") + N("L29") + N("L31"));
    }

    [Fact]
    public void Child_tax_credit_return_attaches_schedule_8812()
    {
        var input = Rules2025Tests.Return2025(FilingStatusConstants.HeadOfHousehold, [Filer()],
            [W2(FilerRoleConstants.Primary, 70000, 4000)], [Child(2015)]);
        var forms = Print(input);
        Assert.Contains(forms, x => x.Form == TaxFormConstants.Schedule8812);
        var s = forms.First(x => x.Form == TaxFormConstants.Schedule8812);
        Assert.Equal("2200", s.Text["L5"]);
    }

    [Fact]
    public void Joint_senior_return_prints_schedule_1A_that_matches_the_engine()
    {
        var input = Rules2025Tests.Return2025(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary, 1950), Filer(FilerRoleConstants.Spouse, 1952)],
            [W2(FilerRoleConstants.Primary, 160000, 20000)]);
        var s = Print(input).First(x => x.Form == TaxFormConstants.Schedule1A);
        Assert.Equal("5400", s.Text["L35"]);
        Assert.Equal("10800", s.Text["L37"]);
    }

    [Fact]
    public void Schedule_1A_is_not_attached_when_there_is_no_deduction()
        => Assert.DoesNotContain(Print(Simple(50000, 5000)), x => x.Form == TaxFormConstants.Schedule1A);

    [Fact]
    public void Earned_income_credit_with_a_child_attaches_schedule_EIC()
    {
        var input = Rules2025Tests.Return2025(FilingStatusConstants.HeadOfHousehold, [Filer()],
            [W2(FilerRoleConstants.Primary, 30000, 1000)], [Child(2015)]);
        var sheet = ReturnCalculator.Calculate(input, Rules2025Tests.Rules2025);
        var forms = Print(input);

        var eic = Assert.Single(forms, x => x.Form == TaxFormConstants.ScheduleEic);
        Assert.Equal([0], eic.DependentIndexes);
        Assert.Equal("2015", string.Concat(Enumerable.Range(1, 4).Select(k => eic.Text[$"Year1.{k}"])));
        Assert.Equal("12", eic.Text["Months1"]);
        Assert.DoesNotContain("C4a.1.Yes", eic.Checked); // born after 2006 and younger than the filer: lines 4a and 4b are skipped
        Assert.Equal(sheet.Get(LineIds.EarnedIncomeCreditPayment).ToString("0"), forms[0].Text["L27a"]);
        Assert.True(sheet.Get(LineIds.EarnedIncomeCreditPayment) > 0);
    }

    [Fact]
    public void Dependent_care_credit_is_refused_until_form_2441_can_be_printed()
    {
        var kid = Child(2018) with { DependentCareExpenses = 3000m };
        var input = Rules2025Tests.Return2025(FilingStatusConstants.HeadOfHousehold, [Filer()],
            [W2(FilerRoleConstants.Primary, 70000, 5000)], [kid]);
        Assert.Throws<FormNotPrintableException>(() => Print(input));
    }
}
