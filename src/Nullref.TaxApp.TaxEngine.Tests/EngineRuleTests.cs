using static Nullref.TaxApp.TaxEngine.Tests.Builders;

namespace Nullref.TaxApp.TaxEngine.Tests;

public class EngineRuleTests
{
    [Fact]
    public void Rules_file_loads_and_validates()
    {
        var provider = new TaxYearRulesProvider();
        Assert.Contains(2026, provider.SupportedTaxYears);
        Assert.Empty(TaxYearRulesValidator.Validate(Rules2026));
    }

    [Fact]
    public void Unknown_year_is_refused()
        => Assert.Throws<ReturnInputException>(() => new TaxYearRulesProvider().Get(1999));

    [Fact]
    public void Validator_rejects_descending_brackets_and_missing_sources()
    {
        var broken = TaxYearRulesProvider.Parse(System.Text.Json.JsonSerializer.Serialize(Rules2026));
        broken.Brackets["Single"][1].UpTo = 100;
        broken.StandardDeduction.Source = "";
        var problems = TaxYearRulesValidator.Validate(broken);
        Assert.Contains(problems, p => p.Contains("brackets.Single[1].upTo"));
        Assert.Contains(problems, p => p.Contains("standardDeduction.source"));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 0)]
    [InlineData(5, 1)]
    [InlineData(24, 2)]
    [InlineData(25, 4)]
    public void Tax_table_small_rows(int income, int expected)
        => Assert.Equal(expected, TaxTable.Compute(income, FilingStatusConstants.Single, Rules2026).Tax);

    [Fact]
    public void Tax_table_rows_cover_zero_to_max_with_no_gaps()
    {
        var rows = TaxTable.GenerateRows(FilingStatusConstants.Single, Rules2026).ToList();
        Assert.Equal(0, rows[0].From);
        Assert.Equal(Rules2026.TaxTable.MaxIncome, rows[^1].ToExclusive);
        for (var i = 1; i < rows.Count; i++) Assert.Equal(rows[i - 1].ToExclusive, rows[i].From);
        Assert.All(rows.Skip(3).Where(r => r.From >= 3000), r => Assert.Equal(50, r.ToExclusive - r.From));
    }

    [Theory]
    [InlineData(FilingStatusConstants.Single, 33900)]
    [InlineData(FilingStatusConstants.MarriedFilingJointly, 72800)]
    [InlineData(FilingStatusConstants.HeadOfHousehold, 99999)]
    public void Lookup_matches_generated_row(FilingStatusConstants status, int income)
    {
        var row = TaxTable.GenerateRows(status, Rules2026).Single(r => r.From <= income && income < r.ToExclusive);
        Assert.Equal(row.Tax, TaxTable.Compute(income, status, Rules2026).Tax);
    }

    [Fact]
    public void Schedule_is_continuous_at_each_bracket_edge()
    {
        foreach (var (name, brackets) in Rules2026.Brackets)
        {
            var status = Enum.Parse<FilingStatusConstants>(name);
            foreach (var edge in brackets.Where(b => b.UpTo is not null).Select(b => b.UpTo!.Value))
                Assert.True(TaxTable.Schedule(edge + 1, status, Rules2026) - TaxTable.Schedule(edge, status, Rules2026) < 1m);
        }
    }

    [Fact]
    public void Steps_never_read_a_line_a_later_step_writes()
    {
        // Running the real sequence is the test: ReturnWorksheet.Get throws if a step reads a line that does not exist yet.
        var input = Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(FilerRoleConstants.Primary, 40000, 3000)], [Child(2020)]);
        var sheet = ReturnCalculator.Calculate(input, Rules2026);
        Assert.Equal(sheet.Lines.Count, sheet.Lines.Select(l => l.LineId).Distinct().Count());
        Assert.All(sheet.Lines, l => Assert.False(string.IsNullOrWhiteSpace(l.Explanation)));
    }

    [Fact]
    public void Born_on_January_1_1962_is_65_for_2026_but_January_2_is_not()
    {
        var a = Return(FilingStatusConstants.Single, [new FilerInput(FilerRoleConstants.Primary, new DateOnly(1962, 1, 1), false)], [W2(FilerRoleConstants.Primary, 40000, 0)]);
        var b = Return(FilingStatusConstants.Single, [new FilerInput(FilerRoleConstants.Primary, new DateOnly(1962, 1, 2), false)], [W2(FilerRoleConstants.Primary, 40000, 0)]);
        Assert.Equal(18150, ReturnCalculator.Calculate(a, Rules2026).Get(LineIds.StandardDeduction));
        Assert.Equal(16100, ReturnCalculator.Calculate(b, Rules2026).Get(LineIds.StandardDeduction));
    }

    [Fact]
    public void Child_turning_17_in_2026_is_not_a_qualifying_child()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 40000, 0)],
            [new DependentInput(new DateOnly(2009, 12, 31), DependentRelationshipConstants.Child, 12, true),
             new DependentInput(new DateOnly(2010, 1, 1), DependentRelationshipConstants.Child, 12, true)]);
        var sheet = ReturnCalculator.Calculate(input, Rules2026);
        Assert.Equal(1, sheet.Get(LineIds.QualifyingChildren));
        Assert.Equal(1, sheet.Get(LineIds.OtherDependents));
    }

    [Fact]
    public void Charitable_deduction_is_capped_by_filing_status()
    {
        var single = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 40000, 0)], gifts: 5000);
        Assert.Equal(1000, ReturnCalculator.Calculate(single, Rules2026).Get(LineIds.CharitableDeduction));
    }

    [Fact]
    public void Tips_without_occupation_code_is_refused()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()],
            [W2(FilerRoleConstants.Primary, 40000, 0, new Box12Input(Box12CodeConstants.TP, 1000))]);
        Assert.Throws<ReturnInputException>(() => ReturnCalculator.Calculate(input, Rules2026));
    }

    [Theory]
    [InlineData(GateReasonConstants.W2AllocatedTips)]
    [InlineData(GateReasonConstants.W2DependentCareBenefits)]
    [InlineData(GateReasonConstants.W2StatutoryEmployee)]
    [InlineData(GateReasonConstants.Box12CodeNotAllowed)]
    [InlineData(GateReasonConstants.MultipleW2PerPerson)]
    public void Unsupported_situations_throw_with_their_gate_reason(GateReasonConstants reason)
    {
        var w2 = W2(FilerRoleConstants.Primary, 40000, 0);
        var w2s = new List<W2Input> { reason switch
        {
            GateReasonConstants.W2AllocatedTips => w2 with { Box8AllocatedTips = 1 },
            GateReasonConstants.W2DependentCareBenefits => w2 with { Box10DependentCareBenefits = 1 },
            GateReasonConstants.W2StatutoryEmployee => w2 with { IsStatutoryEmployee = true },
            GateReasonConstants.Box12CodeNotAllowed => w2 with { Box12Entries = [new Box12Input(Box12CodeConstants.W, 100)] },
            _ => w2
        } };
        if (reason == GateReasonConstants.MultipleW2PerPerson) w2s.Add(w2);

        var ex = Assert.Throws<RuleNotSupportedException>(() =>
            ReturnCalculator.Calculate(Return(FilingStatusConstants.Single, [Filer()], w2s), Rules2026));
        Assert.Equal(reason, ex.Reason);
    }

    [Fact]
    public void Wrong_rules_year_is_refused()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 1, 0)]) with { TaxYear = 2025 };
        Assert.Throws<ReturnInputException>(() => ReturnCalculator.Calculate(input, Rules2026));
    }

    [Fact]
    public void Calculation_is_deterministic()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 50000, 5000)]);
        var first = ReturnCalculator.Calculate(input, Rules2026).Lines;
        var second = ReturnCalculator.Calculate(input, Rules2026).Lines;
        Assert.Equal(first, second);
    }
}
