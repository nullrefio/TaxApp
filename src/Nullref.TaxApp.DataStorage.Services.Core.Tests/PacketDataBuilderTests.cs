using Nullref.TaxApp.DataStorage.Services.Core.Features.Form.Utilities;
using Nullref.TaxApp.Forms;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.DataStorage.Services.Core.Tests;

/// <summary>PacketDataBuilder is pure: these tests need no database, no decryption and no PDF.</summary>
public class PacketDataBuilderTests
{
    private static readonly PersonForPacket Avery = new("Avery", "Alvarez", "123456789");
    private static readonly PersonForPacket Jordan = new("Jordan", "Alvarez", "987654321");

    private static DbEntity.TaxReturn Return(FilingStatusConstants status = FilingStatusConstants.Single) => new()
    {
        TaxYear = 2026,
        FilingStatus = status,
        AddressLine1 = "1 Main St",
        AddressLine2 = null,
        City = "Austin",
        State = UsStateConstants.TX,
        PostalCode = "78701",
    };

    private static DbEntity.CalculationLine Line(string id, TaxFormConstants form, decimal amount)
        => new() { LineId = id, Form = form, Line = "x", Amount = amount, Explanation = string.Empty };

    private static List<DbEntity.CalculationLine> BasicLines() =>
    [
        Line(LineIds.Wages, TaxFormConstants.Form1040, 50000m),
        Line(LineIds.Refund, TaxFormConstants.Form1040, 1177m),
        Line(LineIds.Schedule1ATotal, TaxFormConstants.Schedule1A, 0m),
        Line(LineIds.CreditAfterPhaseOut, TaxFormConstants.Schedule8812, 0m),
    ];

    [Fact]
    public void Single_return_prints_only_the_1040_with_header_values()
    {
        var data = PacketDataBuilder.Build(Return(), BasicLines(), Avery, null, [], 1177m, 0m);

        var form = Assert.Single(data.Forms);
        Assert.Equal(TaxFormConstants.Form1040, form.Key);
        Assert.Equal("50000", form.Value.Text[LineIds.Wages]);
        Assert.Equal("Avery", form.Value.Text[HeaderKeys.PrimaryFirstName]);
        Assert.Equal("123-45-6789", form.Value.Text[HeaderKeys.PrimarySsn]);
        Assert.Equal("Austin", form.Value.Text[HeaderKeys.City]);
        Assert.Equal("TX", form.Value.Text[HeaderKeys.State]);
        Assert.DoesNotContain(HeaderKeys.Apartment, form.Value.Text.Keys);
        Assert.DoesNotContain(HeaderKeys.SpouseFirstName, form.Value.Text.Keys);
        Assert.Contains(HeaderKeys.FilingStatusSingle, form.Value.Checked);
        Assert.Equal("Avery Alvarez", data.Mailing.FilerNames);
        Assert.False(data.Mailing.IsJoint);
        Assert.Equal(1177m, data.Mailing.RefundAmount);
    }

    [Fact]
    public void Schedules_are_included_only_when_they_have_amounts_and_carry_the_names_and_ssn()
    {
        var lines = BasicLines();
        lines.Single(l => l.LineId == LineIds.Schedule1ATotal).Amount = 6000m;
        lines.Single(l => l.LineId == LineIds.CreditAfterPhaseOut).Amount = 4400m;

        var data = PacketDataBuilder.Build(Return(), lines, Avery, null, [], 0m, 0m);

        Assert.Equal([TaxFormConstants.Form1040, TaxFormConstants.Schedule1A, TaxFormConstants.Schedule8812],
            data.Forms.Keys.OrderBy(k => (int)k).ToArray());
        var s1a = data.Forms[TaxFormConstants.Schedule1A];
        Assert.Equal("Avery Alvarez", s1a.Text[HeaderKeys.NamesOnReturn]);
        Assert.Equal("123-45-6789", s1a.Text[HeaderKeys.PrimarySsn]);
        Assert.Equal("6000", s1a.Text[LineIds.Schedule1ATotal]);
    }

    [Fact]
    public void Joint_return_prints_both_names_and_the_joint_checkbox()
    {
        var data = PacketDataBuilder.Build(Return(FilingStatusConstants.MarriedFilingJointly), BasicLines(), Avery, Jordan, [], 0m, 0m);

        var form = data.Forms[TaxFormConstants.Form1040];
        Assert.Equal("Jordan", form.Text[HeaderKeys.SpouseFirstName]);
        Assert.Equal("987-65-4321", form.Text[HeaderKeys.SpouseSsn]);
        Assert.Contains(HeaderKeys.FilingStatusJoint, form.Checked);
        Assert.DoesNotContain(HeaderKeys.FilingStatusSingle, form.Checked);
        Assert.Equal("Avery Alvarez and Jordan Alvarez", data.Mailing.FilerNames);
        Assert.True(data.Mailing.IsJoint);
    }

    [Fact]
    public void Head_of_household_ticks_its_own_box()
    {
        var data = PacketDataBuilder.Build(Return(FilingStatusConstants.HeadOfHousehold), BasicLines(), Avery, null, [], 0m, 0m);
        Assert.Contains(HeaderKeys.FilingStatusHeadOfHousehold, data.Forms[TaxFormConstants.Form1040].Checked);
    }

    [Fact]
    public void Unknown_filing_status_cannot_be_printed()
    {
        Assert.Throws<InvalidOperationException>(() =>
            PacketDataBuilder.Build(Return(FilingStatusConstants.Unknown), BasicLines(), Avery, null, [], 0m, 0m));
    }

    [Fact]
    public void Dependents_pick_the_child_tax_credit_or_other_credit_box_and_stop_at_four()
    {
        var dependents = Enumerable.Range(1, 6)
            .Select(i => new DependentForPacket(new PersonForPacket($"Kid{i}", "Alvarez", "900000000"), DependentRelationshipConstants.Child, QualifiesForChildTaxCredit: i == 1))
            .ToList();

        var form = PacketDataBuilder.Build(Return(), BasicLines(), Avery, null, dependents, 0m, 0m).Forms[TaxFormConstants.Form1040];

        Assert.Equal("Kid1 Alvarez", form.Text[HeaderKeys.DependentName(1)]);
        Assert.Contains(HeaderKeys.DependentChildTaxCredit(1), form.Checked);
        Assert.Contains(HeaderKeys.DependentOtherCredit(2), form.Checked);
        Assert.Contains(HeaderKeys.DependentName(4), form.Text.Keys);
        Assert.DoesNotContain(HeaderKeys.DependentName(5), form.Text.Keys);
        Assert.Equal("900-00-0000", form.Text[HeaderKeys.DependentSsn(1)]);
    }

    [Theory]
    [InlineData(12.5, "13")]
    [InlineData(12.49, "12")]
    [InlineData(0, "0")]
    [InlineData(50000, "50000")]
    public void Amounts_print_as_whole_dollars_rounded_away_from_zero(double amount, string expected)
        => Assert.Equal(expected, PacketDataBuilder.FormatAmount((decimal)amount));

    [Theory]
    [InlineData("123456789", "123-45-6789")]
    [InlineData("12345", "12345")]
    public void Ssn_prints_with_dashes_when_it_has_nine_digits(string digits, string expected)
        => Assert.Equal(expected, PacketDataBuilder.FormatSsn(digits));
}
