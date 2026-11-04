using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.IO;

namespace Nullref.TaxApp.Forms.Tests;

public class PacketBuilderTests
{
    private const string Text1 = "topmostSubform[0].Page1[0].f1_1[0]";
    private const string Text2 = "topmostSubform[0].Page1[0].f1_2[0]";
    private const string Check1 = "topmostSubform[0].Page1[0].c1_1[0]";

    private static byte[] Template()
    {
        using var stream = typeof(PacketBuilderTests).Assembly.GetManifestResourceStream(
            typeof(PacketBuilderTests).Assembly.GetManifestResourceNames().Single(n => n.EndsWith("test-form.pdf")))!;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private sealed class FixtureTemplates : IFormTemplateProvider
    {
        public byte[]? Get(int taxYear, string templateFileName) => templateFileName == "missing.pdf" ? null : Template();
    }

    private static FieldMap Map(string template = "test.pdf", string? extraKeyField = null)
    {
        var map = new FieldMap { TaxYear = 2026, Status = "final" };
        var form = new FormFieldMap { Template = template };
        form.Fields["F1040.Wages"] = Text1;
        form.Fields["Header.PrimaryFirstName"] = Text2;
        form.Fields["Header.FilingStatus.Single"] = Check1;
        if (extraKeyField is not null) form.Fields["F1040.Tax"] = extraKeyField;
        map.Forms["Form1040"] = form;
        return map;
    }

    private static MailingInfo Mailing(decimal refund = 100, decimal owed = 0)
        => new(2026, "Avery Alvarez", UsStateConstants.TX, refund, owed, false);

    private static PacketData Data(FormValues values)
    {
        var data = new PacketData { TaxYear = 2026, Mailing = Mailing() };
        data.Forms[TaxFormConstants.Form1040] = values;
        return data;
    }

    [Fact]
    public void Fill_sets_text_and_checkbox_values()
    {
        var values = new FormValues();
        values.Text["F1040.Wages"] = "50,000";
        values.Text["Header.PrimaryFirstName"] = "Avery";
        values.Checked.Add("Header.FilingStatus.Single");

        using var document = PacketBuilder.Fill(Template(), Map().Forms["Form1040"], values, TaxFormConstants.Form1040);

        Assert.Equal("50,000", ((PdfTextField)PacketBuilder.FindByName(document, Text1)!).Text);
        Assert.Equal("Avery", ((PdfTextField)PacketBuilder.FindByName(document, Text2)!).Text);
        Assert.True(((PdfCheckBoxField)PacketBuilder.FindByName(document, Check1)!).Checked);
    }

    [Fact]
    public void Fill_throws_when_a_mapped_field_is_not_in_the_pdf()
    {
        var values = new FormValues();
        values.Text["F1040.Tax"] = "1";
        var map = Map(extraKeyField: "does.not.exist[0]").Forms["Form1040"];

        Assert.Throws<FormTemplateException>(() => PacketBuilder.Fill(Template(), map, values, TaxFormConstants.Form1040));
    }

    [Fact]
    public void Fill_throws_when_a_value_has_no_mapped_field()
    {
        var values = new FormValues();
        values.Text["F1040.Unmapped"] = "1";
        Assert.Throws<FormTemplateException>(() => PacketBuilder.Fill(Template(), Map().Forms["Form1040"], values, TaxFormConstants.Form1040));
    }

    [Fact]
    public void Build_makes_a_pdf_with_the_form_and_the_mailing_sheet()
    {
        var values = new FormValues();
        values.Text["F1040.Wages"] = "50,000";

        var builder = new PacketBuilder(new FixtureTemplates(), new WhereToFile());
        var bytes = builder.Build(Data(values), Map());

        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(bytes, 0, 4));
        using var result = PdfReader.Open(new MemoryStream(bytes), PdfDocumentOpenMode.Import);
        Assert.Equal(2, result.PageCount);
    }

    [Fact]
    public void Build_refuses_when_the_template_is_not_installed()
    {
        var values = new FormValues();
        values.Text["F1040.Wages"] = "1";
        var builder = new PacketBuilder(new FixtureTemplates(), new WhereToFile());

        Assert.Throws<FormTemplateException>(() => builder.Build(Data(values), Map("missing.pdf")));
    }

    [Fact]
    public void Build_refuses_when_the_map_has_no_entry_for_an_included_form()
    {
        var data = Data(new FormValues());
        data.Forms[TaxFormConstants.Schedule8812] = new FormValues();
        var builder = new PacketBuilder(new FixtureTemplates(), new WhereToFile());

        Assert.Throws<FormTemplateException>(() => builder.Build(data, Map()));
    }

    [Fact]
    public void Embedded_data_files_load_and_are_honest_about_their_state()
    {
        var map = FieldMap.LoadEmbedded(2026);
        var where = WhereToFile.LoadEmbedded(2026);
        Assert.Equal(2026, map.TaxYear);
        Assert.Equal("unmapped", map.Status);
        Assert.Equal("unpopulated", where.Status);
        Assert.Null(where.Find(UsStateConstants.TX));
    }

    [Fact]
    public void Where_to_file_picks_the_center_by_state()
    {
        var where = WhereToFile.Parse("""{"taxYear":2026,"status":"final","centers":[{"states":["TX","OK"],"addressWithoutPayment":["A"],"addressWithPayment":["B"]}]}""");
        Assert.NotNull(where.Find(UsStateConstants.TX));
        Assert.Null(where.Find(UsStateConstants.OH));
    }
}
