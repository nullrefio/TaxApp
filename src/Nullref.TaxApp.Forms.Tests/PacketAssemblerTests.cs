using Nullref.TaxApp.TaxEngine.Printing;

namespace Nullref.TaxApp.Forms.Tests;

/// <summary>PacketAssembler is pure: these tests need no database, no decryption and no PDF.</summary>
public class PacketAssemblerTests
{
    private static readonly PacketPerson Avery = new("Avery", "Alvarez", "123-45-6789");
    private static readonly PacketPerson Jordan = new("Jordan", "Alvarez", "987654321");
    private static readonly PacketAddress Address = new("1 Main St", null, "Austin", UsStateConstants.TX, "78701");

    private static IReadOnlyList<PrintedForm> Printed(params TaxFormConstants[] extra)
    {
        var main = new PrintedForm(TaxFormConstants.Form1040);
        main.Text["L1a"] = "50000";
        var list = new List<PrintedForm> { main };
        foreach (var form in extra)
        {
            var f = new PrintedForm(form);
            f.Text["L1"] = "1";
            list.Add(f);
        }

        return list;
    }

    private static PacketData Assemble(
        FilingStatusConstants status = FilingStatusConstants.Single,
        PacketPerson? spouse = null,
        IReadOnlyList<PacketDependent>? dependents = null,
        IReadOnlyList<PrintedForm>? printed = null,
        PacketAddress? address = null)
        => PacketAssembler.Assemble(2025, status, address ?? Address, Avery, spouse, dependents ?? [], printed ?? Printed(), 1177m, 0m);

    [Fact]
    public void Single_return_has_header_values_and_mailing_info()
    {
        var data = Assemble();

        var form = Assert.Single(data.Forms).Values;
        Assert.Equal("50000", form.Text["L1a"]);
        Assert.Equal("Avery", form.Text[HeaderKeys.PrimaryFirstName]);
        Assert.Equal("123456789", form.Text[HeaderKeys.PrimarySsn]);
        Assert.Equal("Austin", form.Text[HeaderKeys.City]);
        Assert.Equal("TX", form.Text[HeaderKeys.State]);
        Assert.DoesNotContain(HeaderKeys.Apartment, form.Text.Keys);
        Assert.DoesNotContain(HeaderKeys.SpouseFirstName, form.Text.Keys);
        Assert.Contains(HeaderKeys.FilingStatusSingle, form.Checked);
        Assert.Equal("Avery Alvarez", data.Mailing.FilerNames);
        Assert.False(data.Mailing.IsJoint);
        Assert.Equal(1177m, data.Mailing.RefundAmount);
    }

    [Fact]
    public void Apartment_is_printed_when_there_is_one()
    {
        var data = Assemble(address: Address with { Line2 = "Apt 2" });
        Assert.Equal("Apt 2", data.Get(TaxFormConstants.Form1040)!.Text[HeaderKeys.Apartment]);
    }

    [Fact]
    public void Schedules_carry_the_names_and_the_ssn_without_dashes()
    {
        var data = Assemble(printed: Printed(TaxFormConstants.Schedule1A, TaxFormConstants.Schedule8812));

        Assert.Equal(3, data.Forms.Count);
        var s1a = data.Get(TaxFormConstants.Schedule1A)!;
        Assert.Equal("Avery Alvarez", s1a.Text[HeaderKeys.NamesOnReturn]);
        Assert.Equal("123456789", s1a.Text[HeaderKeys.PrimarySsn]);
        Assert.Equal("1", s1a.Text["L1"]);
    }

    [Fact]
    public void A_second_copy_of_form_8889_carries_the_spouses_ssn()
    {
        var primary = new PrintedForm(TaxFormConstants.Form8889, nameof(FilerRoleConstants.Primary));
        var spouse = new PrintedForm(TaxFormConstants.Form8889, nameof(FilerRoleConstants.Spouse));
        var data = Assemble(FilingStatusConstants.MarriedFilingJointly, Jordan, printed: [.. Printed(), primary, spouse]);

        Assert.Equal("123456789", data.Get(TaxFormConstants.Form8889, nameof(FilerRoleConstants.Primary))!.Text[HeaderKeys.PrimarySsn]);
        Assert.Equal("987654321", data.Get(TaxFormConstants.Form8889, nameof(FilerRoleConstants.Spouse))!.Text[HeaderKeys.PrimarySsn]);
    }

    [Fact]
    public void Joint_return_prints_both_names_and_the_joint_checkbox()
    {
        var data = Assemble(FilingStatusConstants.MarriedFilingJointly, Jordan);

        var form = data.Get(TaxFormConstants.Form1040)!;
        Assert.Equal("Jordan", form.Text[HeaderKeys.SpouseFirstName]);
        Assert.Equal("987654321", form.Text[HeaderKeys.SpouseSsn]);
        Assert.Contains(HeaderKeys.FilingStatusJoint, form.Checked);
        Assert.DoesNotContain(HeaderKeys.FilingStatusSingle, form.Checked);
        Assert.Equal("Avery Alvarez and Jordan Alvarez", data.Mailing.FilerNames);
        Assert.True(data.Mailing.IsJoint);
    }

    [Fact]
    public void Head_of_household_ticks_its_own_box()
        => Assert.Contains(HeaderKeys.FilingStatusHeadOfHousehold, Assemble(FilingStatusConstants.HeadOfHousehold).Get(TaxFormConstants.Form1040)!.Checked);

    [Fact]
    public void Unknown_filing_status_cannot_be_printed()
        => Assert.Throws<InvalidOperationException>(() => Assemble(FilingStatusConstants.Unknown));

    [Fact]
    public void A_return_without_form_1040_cannot_be_assembled()
        => Assert.Throws<InvalidOperationException>(() => Assemble(printed: [new PrintedForm(TaxFormConstants.Schedule1A)]));

    private static PacketDependent Kid(int i, bool childCredit = true)
        => new(new PacketPerson($"Kid{i}", "Alvarez", "900000000"), DependentRelationshipConstants.Child, childCredit,
            LivedWithFilerMoreThanHalfYear: true, IsFullTimeStudent: i == 2, IsPermanentlyDisabled: false);

    [Fact]
    public void Dependents_fill_their_columns_and_pick_the_credit_box()
    {
        var form = Assemble(dependents: [Kid(1), Kid(2, childCredit: false)]).Get(TaxFormConstants.Form1040)!;

        Assert.Equal("Kid1", form.Text[HeaderKeys.DependentFirstName(1)]);
        Assert.Equal("Alvarez", form.Text[HeaderKeys.DependentLastName(1)]);
        Assert.Equal("900000000", form.Text[HeaderKeys.DependentSsn(1)]);
        Assert.Equal("Child", form.Text[HeaderKeys.DependentRelationship(1)]);
        Assert.Contains(HeaderKeys.DependentChildTaxCredit(1), form.Checked);
        Assert.Contains(HeaderKeys.DependentOtherCredit(2), form.Checked);
        Assert.Contains(HeaderKeys.DependentLivedMoreThanHalfYear(1), form.Checked);
        Assert.Contains(HeaderKeys.DependentStudent(2), form.Checked);
        Assert.DoesNotContain(HeaderKeys.DependentStudent(1), form.Checked);
    }

    [Fact]
    public void More_than_four_dependents_are_refused_rather_than_silently_dropped()
        => Assert.Throws<FormNotPrintableException>(() => Assemble(dependents: Enumerable.Range(1, 5).Select(i => Kid(i)).ToList()));

    [Theory]
    [InlineData(12.5, "13")]
    [InlineData(12.49, "12")]
    [InlineData(0, "0")]
    [InlineData(50000, "50000")]
    public void Amounts_print_as_whole_dollars_rounded_away_from_zero(double amount, string expected)
        => Assert.Equal(expected, PacketAssembler.FormatAmount((decimal)amount));
}
