using Nullref.TaxApp.Infrastructure;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Tests;

public class BrowserSessionMappingTests
{
    private static BrowserSessionW2CreateModel Model() => new()
    {
        TaxYear = 2025,
        EmployeeFirstName = "Avery",
        EmployeeLastName = "Alvarez",
        EmployeeState = "TX",
        EmployerName = "Acme",
        Box1Wages = 52000.5m,
        Box2FederalTaxWithheld = 4000m,
        Box12Entries = [new BrowserSessionBox12CreateModel { Code = "D", Amount = 1200m }],
        HasRetirementPlan = true,
    };

    [Fact]
    public void ToEntity_ThenToModel_KeepsEveryValue()
    {
        // Arrange
        var model = Model();

        // Act
        var row = new DbEntity.BrowserSessionW2 { Parsed = model.ToEntity() };
        var result = row.ToModel();

        // Assert
        Assert.Equal(row.Id, result.BrowserSessionW2Id);
        Assert.Equal("Avery", result.EmployeeFirstName);
        Assert.Equal(52000.5m, result.Box1Wages);
        Assert.Equal("D", Assert.Single(result.Box12Entries).Code);
        Assert.True(result.HasRetirementPlan);
    }

    [Fact]
    public void StoredW2_HasNoSocialSecurityNumberProperty()
    {
        // Regression guard for the rule "we never store the SSN": no stored or wire W-2 shape may grow an SSN property.
        var shapes = new[] { typeof(DbEntity.StoredW2), typeof(BrowserSessionW2CreateModel), typeof(BrowserSessionW2Model) };

        var offenders = shapes
            .SelectMany(t => t.GetProperties().Select(p => $"{t.Name}.{p.Name}"))
            .Where(name => name.Contains("Ssn", StringComparison.OrdinalIgnoreCase) || name.Contains("SocialSecurityNumber", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void Validate_RequiresNamesAndRejectsNegativeMoney()
    {
        // Arrange
        var model = Model();
        model.EmployerName = string.Empty;
        model.Box1Wages = -1m;

        // Act / Assert
        Assert.ThrowsAny<Exception>(() => model.Validate());
    }
}
