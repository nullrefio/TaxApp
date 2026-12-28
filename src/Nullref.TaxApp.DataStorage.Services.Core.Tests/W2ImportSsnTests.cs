using Nullref.TaxApp.DataStorage.Services.Core.Features.W2Import.Services;
using Nullref.TaxApp.Forms.W2Import;

namespace Nullref.TaxApp.DataStorage.Services.Core.Tests;

public class W2ImportSsnTests
{
    [Fact]
    public void WithoutSsn_DropsEverySocialSecurityDigitAndKeepsTheRest()
    {
        var parsed = new ParsedW2
        {
            TaxYear = 2025,
            Employee = new ParsedW2Employee { FirstName = "Avery", LastName = "Alvarez", Ssn = "971114452", SsnLast4 = "4452", State = "TX" },
            Employer = new ParsedW2Employer { Name = "Acme" },
            Box1Wages = 52000m,
            Box12Entries = [new ParsedBox12Entry { Code = "D", Amount = 1200m }],
            Warnings = ["Check box 5"],
        };

        var result = W2ImportService.WithoutSsn(parsed);

        Assert.Null(result.Employee.Ssn);
        Assert.Null(result.Employee.SsnLast4);
        Assert.Equal("Avery", result.Employee.FirstName);
        Assert.Equal("TX", result.Employee.State);
        Assert.Equal("Acme", result.Employer.Name);
        Assert.Equal(52000m, result.Box1Wages);
        Assert.Single(result.Box12Entries);
        Assert.Single(result.Warnings);
    }
}
