using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.IncomeDocument.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;

namespace Nullref.TaxApp.DataStorage.Services.Core.Tests;

public class IncomeDocumentServiceTests
{
    private static IncomeDocumentWriteModel Model(IncomeDocumentKindConstants kind) => new() { Kind = kind, PayerName = "Payer" };

    [Fact]
    public void Plain_documents_pass()
    {
        IncomeDocumentService.ThrowIfInvalid(Model(IncomeDocumentKindConstants.Interest));
        IncomeDocumentService.ThrowIfInvalid(Model(IncomeDocumentKindConstants.Unemployment));
        var dividends = Model(IncomeDocumentKindConstants.Dividends);
        dividends.OrdinaryDividends = 100m;
        dividends.QualifiedDividends = 80m;
        IncomeDocumentService.ThrowIfInvalid(dividends);
    }

    [Theory]
    [InlineData(IncomeDocumentKindConstants.Dividends, "Section199A")]
    [InlineData(IncomeDocumentKindConstants.Dividends, "ForeignTax")]
    [InlineData(IncomeDocumentKindConstants.SocialSecurity, "LumpSum")]
    public void Boxes_the_engine_cannot_handle_stop_the_entry(IncomeDocumentKindConstants kind, string box)
    {
        var model = Model(kind);
        model.NetBenefits = 1000m;
        if (box == "Section199A") model.Section199ADividends = 10m;
        if (box == "ForeignTax") model.ForeignTaxPaid = 10m;
        if (box == "LumpSum") model.IncludesPriorYearLumpSum = true;

        Assert.ThrowsAny<Exception>(() => IncomeDocumentService.ThrowIfInvalid(model));
    }

    [Fact]
    public void Inconsistent_boxes_are_refused()
    {
        var dividends = Model(IncomeDocumentKindConstants.Dividends);
        dividends.OrdinaryDividends = 50m;
        dividends.QualifiedDividends = 60m;
        Assert.ThrowsAny<Exception>(() => IncomeDocumentService.ThrowIfInvalid(dividends));

        var retirement = Model(IncomeDocumentKindConstants.Retirement);
        retirement.GrossDistribution = 100m;
        retirement.TaxableAmount = 100m;
        Assert.ThrowsAny<Exception>(() => IncomeDocumentService.ThrowIfInvalid(retirement)); // no box 7 code

        retirement.DistributionCode = RetirementDistributionCodeConstants.Normal;
        retirement.TaxableAmount = 200m;
        Assert.ThrowsAny<Exception>(() => IncomeDocumentService.ThrowIfInvalid(retirement));

        Assert.ThrowsAny<Exception>(() => IncomeDocumentService.ThrowIfInvalid(Model(IncomeDocumentKindConstants.SocialSecurity)));
        Assert.ThrowsAny<Exception>(() => IncomeDocumentService.ThrowIfInvalid(Model(IncomeDocumentKindConstants.Unknown)));
    }

    [Fact]
    public void Sales_pass_only_when_basis_was_reported_and_nothing_is_adjusted()
    {
        var sale = Model(IncomeDocumentKindConstants.Sale);
        sale.Proceeds = 5000m;
        sale.CostBasis = 3000m;
        IncomeDocumentService.ThrowIfInvalid(sale);

        sale.BasisReportedToIrs = false;
        Assert.ThrowsAny<Exception>(() => IncomeDocumentService.ThrowIfInvalid(sale));

        sale.BasisReportedToIrs = true;
        sale.HasAdjustments = true;
        Assert.ThrowsAny<Exception>(() => IncomeDocumentService.ThrowIfInvalid(sale));
    }
}
