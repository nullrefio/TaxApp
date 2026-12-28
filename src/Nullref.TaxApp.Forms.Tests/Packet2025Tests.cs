using Nullref.TaxApp.TaxEngine;
using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Printing;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;
using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.IO;

namespace Nullref.TaxApp.Forms.Tests;

/// <summary>Return input -> engine -> printed lines -> the real 2025 IRS PDFs, then the values are read back out of the PDF.</summary>
public class Packet2025Tests
{
    private static readonly TaxYearRules Rules = new TaxYearRulesProvider().Get(2025);
    private static readonly PacketPerson Avery = new("Avery", "Alvarez", "123-45-6789");
    private static readonly PacketPerson Jordan = new("Jordan", "Alvarez", "987654321");
    private static readonly PacketAddress Address = new("1 Main St", "Apt 2", "Austin", UsStateConstants.TX, "78701");

    private static FilerInput Filer(FilerRoleConstants role = FilerRoleConstants.Primary, int birthYear = 1990)
        => new(role, new DateOnly(birthYear, 6, 15), false);

    private static W2Input W2(FilerRoleConstants role, decimal wages, decimal withheld, decimal? medicareWages = null, params Box12Input[] box12)
        => new(role, wages, withheld, Math.Round(wages * 0.062m), medicareWages ?? wages, Math.Round((medicareWages ?? wages) * 0.0145m), 0m, 0m, 0m, false, null, box12);

    private static DependentInput Child(int birthYear)
        => new(new DateOnly(birthYear, 3, 1), DependentRelationshipConstants.Child, 12, true);

    private static ReturnInput Return(FilingStatusConstants status, IReadOnlyList<FilerInput> filers, IReadOnlyList<W2Input> w2s, IReadOnlyList<DependentInput>? dependents = null)
        => new(2025, status, filers, dependents ?? [], w2s, 0m);

    private static (PacketData Data, ReturnWorksheet Sheet, byte[] Pdf) Print(ReturnInput input, bool spouse = false)
    {
        var sheet = ReturnCalculator.Calculate(input, Rules);
        var printed = FormLineBuilder.Build(input, sheet.Lines, Rules);
        var dependents = input.Dependents.Select((d, i) => new PacketDependent(
            new PacketPerson($"Kid{i + 1}", "Alvarez", "900-00-000" + i), d.Relationship,
            Nullref.TaxApp.TaxEngine.Steps.Schedule8812Step.IsQualifyingChild(d, 2025, Rules), d.MonthsLivedWithFiler > 6, d.IsFullTimeStudent, d.IsPermanentlyDisabled)).ToList();
        var data = PacketAssembler.Assemble(2025, input.FilingStatus, Address, Avery, spouse ? Jordan : null, dependents, printed,
            sheet.Get(LineIds.Refund), sheet.Get(LineIds.AmountOwed));
        var pdf = new PacketBuilder(new EmbeddedFormTemplateProvider(), WhereToFile.LoadEmbedded(2025)).Build(data, FieldMap.LoadEmbedded(2025));
        return (data, sheet, pdf);
    }

    /// <summary>
    /// The text printed inside a field of the 1040 (which is the first form in the packet): the field's box is found in the
    /// IRS template, then the packet page's letters inside that box are read back, the way a person would read the page.
    /// </summary>
    private static string Read(byte[] pdf, int page, string fieldName)
    {
        var template = new EmbeddedFormTemplateProvider().Get(2025, "f1040.pdf")!;
        using var source = PdfReader.Open(new MemoryStream(template), PdfDocumentOpenMode.Import);
        var annotations = source.Pages[page].Annotations;
        for (var i = 0; i < annotations.Count; i++)
        {
            var a = annotations[i];
            if (a.Elements.GetString("/T") != fieldName) continue;

            var r = a.Rectangle;
            using var packet = UglyToad.PdfPig.PdfDocument.Open(pdf);
            var letters = packet.GetPage(page + 1).Letters
                .Where(l => l.GlyphRectangle.Centroid.X >= r.X1 && l.GlyphRectangle.Centroid.X <= r.X2
                            && l.GlyphRectangle.Centroid.Y >= r.Y1 && l.GlyphRectangle.Centroid.Y <= r.Y2)
                .OrderBy(l => l.GlyphRectangle.Left);
            return string.Concat(letters.Select(l => l.Value));
        }

        throw new InvalidOperationException($"{fieldName} is not on page {page + 1} of the 1040.");
    }

    [Fact]
    public void Simple_return_fills_the_1040_with_header_and_every_line()
    {
        var (data, sheet, pdf) = Print(Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 50000, 5000)]));

        Assert.Single(data.Forms);
        Assert.Equal("50000", Read(pdf, 0, "f1_47[0]")); // line 1a
        Assert.Equal("Avery", Read(pdf, 0, "f1_14[0]"));
        Assert.Equal("123456789", Read(pdf, 0, "f1_16[0]")); // comb SSN: digits only
        Assert.Equal("Austin", Read(pdf, 0, "f1_22[0]"));
        Assert.Equal("15750", Read(pdf, 1, "f2_02[0]")); // 12e
        Assert.Equal(sheet.Get(LineIds.TotalTax).ToString("0"), Read(pdf, 1, "f2_16[0]")); // 24
        Assert.Equal(sheet.Get(LineIds.Refund).ToString("0"), Read(pdf, 1, "f2_30[0]")); // 34
        Assert.Equal(sheet.Get(LineIds.Refund).ToString("0"), Read(pdf, 1, "f2_31[0]")); // 35a
        Assert.Equal(3, new PdfPageCounter().Count(pdf)); // 1040 is two pages, then the mailing sheet
    }

    [Fact]
    public void Family_return_includes_dependents_and_schedule_8812()
    {
        var input = Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(FilerRoleConstants.Primary, 70000, 4000)], [Child(2015), Child(2018)]);
        var (data, sheet, pdf) = Print(input);

        Assert.NotNull(data.Get(TaxFormConstants.Schedule8812));
        Assert.Equal("Kid1", Read(pdf, 0, "f1_31[0]"));
        Assert.Equal("Child", Read(pdf, 0, "f1_43[0]"));
        Assert.Equal(sheet.Get(LineIds.NonrefundableCredit).ToString("0"), Read(pdf, 1, "f2_11[0]")); // 1040 line 19
        Assert.True(sheet.Get(LineIds.NonrefundableCredit) > 0);
    }

    [Fact]
    public void Joint_senior_return_includes_schedule_1A_and_both_names()
    {
        var input = Return(FilingStatusConstants.MarriedFilingJointly,
            [Filer(FilerRoleConstants.Primary, 1950), Filer(FilerRoleConstants.Spouse, 1952)],
            [W2(FilerRoleConstants.Primary, 160000, 20000)]);
        var (data, sheet, pdf) = Print(input, spouse: true);

        var s1a = data.Get(TaxFormConstants.Schedule1A)!;
        Assert.Equal("Avery Alvarez and Jordan Alvarez", s1a.Text[HeaderKeys.NamesOnReturn]);
        Assert.Equal("10800", s1a.Text["L37"]);
        Assert.Equal(sheet.Get(LineIds.Schedule1ADeduction).ToString("0"), Read(pdf, 1, "f2_04[0]")); // 1040 line 13b
        Assert.Equal("987654321", Read(pdf, 0, "f1_19[0]"));
    }

    [Fact]
    public void High_earner_gets_form_8959_and_schedule_2()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 250000, 60000, 250000)]);
        var (data, sheet, _) = Print(input);

        Assert.NotNull(data.Get(TaxFormConstants.Form8959));
        Assert.NotNull(data.Get(TaxFormConstants.Schedule2));
        Assert.Equal(sheet.Get(LineIds.AdditionalMedicareTax).ToString("0"), data.Get(TaxFormConstants.Schedule2)!.Text["L11"]);
    }

    [Fact]
    public void Earned_income_credit_with_a_child_prints_schedule_EIC_with_the_childs_details()
    {
        var input = Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(FilerRoleConstants.Primary, 30000, 1000)], [Child(2015)]);
        var (data, sheet, pdf) = Print(input);

        var eic = data.Get(TaxFormConstants.ScheduleEic)!;
        Assert.Equal("Kid1 Alvarez", eic.Text["Child1.Name"]);
        Assert.Equal("900000000", eic.Text["Child1.Ssn"]);
        Assert.Equal("Child", eic.Text["Child1.Relationship"]);
        Assert.Equal("12", eic.Text["Months1"]);
        Assert.Equal(sheet.Get(LineIds.EarnedIncomeCreditPayment).ToString("0"), Read(pdf, 1, "f2_23[0]")); // 1040 line 27a
        Assert.True(sheet.Get(LineIds.EarnedIncomeCreditPayment) > 0);
        Assert.Equal(2 + 2 + 2 + 1, new PdfPageCounter().Count(pdf)); // 1040, Schedule EIC, Schedule 8812 (two pages each), mailing sheet
    }

    [Fact]
    public void A_return_the_app_cannot_fully_print_is_refused_instead_of_printed_incomplete()
    {
        var withCare = Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(FilerRoleConstants.Primary, 70000, 5000)],
            [Child(2018) with { DependentCareExpenses = 3000m }]);
        Assert.Throws<FormNotPrintableException>(() => Print(withCare));
    }

    [Fact]
    public void More_than_four_dependents_are_refused()
    {
        var input = Return(FilingStatusConstants.HeadOfHousehold, [Filer()], [W2(FilerRoleConstants.Primary, 120000, 15000)],
            [Child(2010), Child(2011), Child(2012), Child(2013), Child(2014)]);
        Assert.Throws<FormNotPrintableException>(() => Print(input));
    }

    [Fact]
    public void Adjustments_and_an_hsa_attach_schedule_1_and_form_8889()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 60000, 6000)]) with
        {
            HsaAccounts = [new HsaInput(FilerRoleConstants.Primary, Enumerable.Repeat(HsaCoverageConstants.SelfOnly, 12).ToList(), 2000m, 0m, 0m, 1m, false)],
            StudentLoanInterest = 1200m,
        };
        var (data, sheet, _) = Print(input);

        var s1 = data.Get(TaxFormConstants.Schedule1)!;
        Assert.Equal(sheet.Get(LineIds.AdjustedGrossIncome).ToString("0"), data.Get(TaxFormConstants.Form1040)!.Text["L11a"]);
        Assert.Equal(sheet.Get(LineIds.StudentLoanInterestDeduction).ToString("0"), s1.Text["L21"]);
        Assert.Equal(sheet.Get(LineIds.HsaDeduction).ToString("0"), s1.Text["L13"]);
        var f8889 = data.Get(TaxFormConstants.Form8889, nameof(FilerRoleConstants.Primary))!;
        Assert.Equal("2000", f8889.Text["L2"]);
        Assert.Contains("C1.SelfOnly", f8889.Checked);
    }

    [Fact]
    public void Savers_credit_attaches_form_8880_and_schedule_3()
    {
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 20000, 1000)]) with
        {
            RetirementSavings = [new RetirementSavingInput(FilerRoleConstants.Primary, 0m, 1500m, 0m)],
        };
        var (data, sheet, _) = Print(input);

        Assert.True(sheet.Get(LineIds.SaversCredit) > 0);
        Assert.Equal(sheet.Get(LineIds.SaversCredit).ToString("0"), data.Get(TaxFormConstants.Schedule3)!.Text["L4"]);
        Assert.Equal(sheet.Get(LineIds.SaversCredit).ToString("0"), data.Get(TaxFormConstants.Form8880)!.Text["L12"]);
    }

    [Fact]
    public void Unemployment_and_an_early_ira_distribution_attach_schedules_1_and_2()
    {
        var docs = new IncomeDocumentsInput([], [], [],
            [new RetirementDistributionInput(FilerRoleConstants.Primary, true, 10000m, 10000m, 1000m, RetirementDistributionCodeConstants.EarlyNoException)],
            [new UnemploymentInput(FilerRoleConstants.Primary, 3000m, 0m)]);
        var input = Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 40000, 3000)]) with { IncomeDocuments = docs };
        var (data, sheet, _) = Print(input);

        Assert.Equal("3000", data.Get(TaxFormConstants.Schedule1)!.Text["L7"]);
        var s2 = data.Get(TaxFormConstants.Schedule2)!;
        Assert.Equal(sheet.Get(LineIds.EarlyDistributionTax).ToString("0"), s2.Text["L8"]);
        Assert.Equal("10000", data.Get(TaxFormConstants.Form1040)!.Text["L4a"]);
    }

    [Fact]
    public void Write_sample_packets_when_asked()
    {
        var dir = Environment.GetEnvironmentVariable("FORMS_PROBE_DIR");
        if (string.IsNullOrEmpty(dir)) return;

        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "sample-family.pdf"), Print(
            Return(FilingStatusConstants.MarriedFilingJointly, [Filer(FilerRoleConstants.Primary, 1985), Filer(FilerRoleConstants.Spouse, 1986)],
                [W2(FilerRoleConstants.Primary, 82000, 7600), W2(FilerRoleConstants.Spouse, 41000, 3100)], [Child(2015), Child(2018)]) with
            { RetirementSavings = [new RetirementSavingInput(FilerRoleConstants.Primary, 0m, 1000m, 0m)] }, spouse: true).Pdf);
        File.WriteAllBytes(Path.Combine(dir, "sample-single.pdf"), Print(
            Return(FilingStatusConstants.Single, [Filer()], [W2(FilerRoleConstants.Primary, 52000, 4100)])).Pdf);
    }

    [Theory]
    [InlineData("FosterChild", "Foster child")]
    [InlineData("Child", "Child")]
    public void Relationship_prints_as_words(string name, string expected)
        => Assert.Equal(expected, PacketAssembler.RelationshipText(Enum.Parse<DependentRelationshipConstants>(name)));

    private sealed class PdfPageCounter
    {
        public int Count(byte[] pdf)
        {
            using var document = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Import);
            return document.PageCount;
        }
    }
}
