using System.Text.Json;
using Nullref.TaxApp.Forms.W2Import;
using PdfSharp.Pdf;

namespace Nullref.TaxApp.Forms.Tests;

/// <summary>
/// Parses every mock W-2 in <c>mock-returns/</c> and compares it with <c>manifest.json</c>, the generator's ground truth.
/// </summary>
public class W2PdfParserTests
{
    private static readonly string MockReturns = FindMockReturns();
    private readonly W2PdfParser _parser = new();

    public static IEnumerable<object[]> Documents()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(MockReturns, "manifest.json")));
        return manifest.RootElement.EnumerateArray().Select(e => new object[] { e.GetProperty("file").GetString()! }).ToList();
    }

    [Theory]
    [MemberData(nameof(Documents))]
    public void Parse_MatchesManifest(string file)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(MockReturns, "manifest.json")));
        var expected = manifest.RootElement.EnumerateArray().Single(e => e.GetProperty("file").GetString() == file);

        using var stream = File.OpenRead(Path.Combine(MockReturns, file));
        var actual = _parser.Parse(stream);

        var employee = expected.GetProperty("employee");
        var employer = expected.GetProperty("employer");
        var boxes = expected.GetProperty("boxes");

        Assert.Equal(expected.GetProperty("taxYear").GetInt32(), actual.TaxYear);
        Assert.Equal(employee.GetProperty("firstName").GetString(), actual.Employee.FirstName);
        Assert.Equal(employee.GetProperty("middleInitial").GetString(), actual.Employee.MiddleInitial);
        Assert.Equal(employee.GetProperty("lastName").GetString(), actual.Employee.LastName);
        Assert.Equal(employee.GetProperty("ssn").GetString()!.Replace("-", string.Empty), actual.Employee.Ssn);
        Assert.Equal(employee.GetProperty("addressLine1").GetString(), actual.Employee.AddressLine1);
        var cityStateZip = employee.GetProperty("cityStateZip").GetString()!;
        Assert.Equal($"{actual.Employee.City}, {actual.Employee.State} {actual.Employee.PostalCode}", cityStateZip);

        Assert.Equal(employer.GetProperty("name").GetString(), actual.Employer.Name);
        Assert.Equal(employer.GetProperty("ein").GetString(), actual.Employer.Ein);
        Assert.Equal(employer.GetProperty("addressLine1").GetString(), actual.Employer.AddressLine1);
        Assert.Equal(employer.GetProperty("cityStateZip").GetString(), actual.Employer.CityStateZip);

        Assert.Equal(boxes.GetProperty("1").GetDecimal(), actual.Box1Wages);
        Assert.Equal(boxes.GetProperty("2").GetDecimal(), actual.Box2FederalTaxWithheld);
        Assert.Equal(boxes.GetProperty("3").GetDecimal(), actual.Box3SocialSecurityWages);
        Assert.Equal(boxes.GetProperty("4").GetDecimal(), actual.Box4SocialSecurityTaxWithheld);
        Assert.Equal(boxes.GetProperty("5").GetDecimal(), actual.Box5MedicareWages);
        Assert.Equal(boxes.GetProperty("6").GetDecimal(), actual.Box6MedicareTaxWithheld);

        // The mock W-2s carry no tips, allocated tips or dependent care benefits.
        Assert.Equal(0m, actual.Box7SocialSecurityTips);
        Assert.Equal(0m, actual.Box8AllocatedTips);
        Assert.Equal(0m, actual.Box10DependentCareBenefits);

        var expectedCodes = boxes.GetProperty("12").EnumerateArray()
            .Select(c => (c.GetProperty("code").GetString()!, c.GetProperty("amount").GetDecimal())).ToList();
        Assert.Equal(expectedCodes, actual.Box12Entries.Select(c => (c.Code, c.Amount)).ToList());

        Assert.Equal(boxes.GetProperty("13").GetProperty("retirementPlan").GetBoolean(), actual.HasRetirementPlan);
        Assert.False(actual.IsStatutoryEmployee);
        Assert.False(actual.HasThirdPartySickPay);
        Assert.Empty(actual.Warnings);
    }

    [Fact]
    public void Parse_FormThatIsNotAW2_IsRefused()
    {
        var assembly = typeof(W2PdfParserTests).Assembly;
        using var stream = assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(n => n.EndsWith("test-form.pdf")))!;

        var error = Assert.Throws<W2ParseException>(() => _parser.Parse(stream));
        Assert.Contains("does not look like a W-2", error.Message);
    }

    [Fact]
    public void Parse_PdfWithoutText_IsRefusedAsAScan()
    {
        using var document = new PdfDocument();
        document.AddPage();
        using var stream = new MemoryStream();
        document.Save(stream, closeStream: false);
        stream.Position = 0;

        var error = Assert.Throws<W2ParseException>(() => _parser.Parse(stream));
        Assert.Contains("no readable text", error.Message);
    }

    [Fact]
    public void Parse_NotAPdf_IsRefused()
    {
        using var stream = new MemoryStream("this is not a pdf"u8.ToArray());

        Assert.Throws<W2ParseException>(() => _parser.Parse(stream));
    }

    [Fact]
    public void Parse_ErrorMessagesDoNotContainValuesFromTheDocument()
    {
        // Messages are shown to the person and must never echo document contents such as an SSN.
        var file = Directory.GetFiles(Path.Combine(MockReturns, "2026"), "*.pdf").First();
        using var stream = File.OpenRead(file);
        var parsed = _parser.Parse(stream);

        Assert.All(parsed.Warnings, w => Assert.DoesNotContain(parsed.Employee.Ssn ?? "no-ssn", w));
    }

    private static string FindMockReturns()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "mock-returns");
            if (File.Exists(Path.Combine(candidate, "manifest.json"))) return candidate;
        }

        throw new DirectoryNotFoundException("mock-returns/manifest.json was not found above the test output folder.");
    }
}
