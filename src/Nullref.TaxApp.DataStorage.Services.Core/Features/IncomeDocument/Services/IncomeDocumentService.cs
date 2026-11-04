using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.IncomeDocument.Services;

public interface IIncomeDocumentService
{
    [CommandMethod]
    Task<IncomeDocumentModel> Create(Guid taxReturnId, IncomeDocumentWriteModel model);

    [CommandMethod]
    Task<IncomeDocumentModel> Update(Guid taxReturnId, Guid incomeDocumentId, IncomeDocumentWriteModel model);

    [CommandMethod]
    Task Delete(Guid taxReturnId, Guid incomeDocumentId);
}

/// <summary>
/// 1099-INT, 1099-DIV, SSA-1099, 1099-R and 1099-G entry. Boxes the engine cannot handle (1099-DIV boxes 5 and 7, an
/// SSA-1099 lump sum) stop the entry with the gate reason, so the wizard never holds a document the engine would refuse.
/// </summary>
[ScopedLifetime]
public class IncomeDocumentService : ReturnServiceBase, IIncomeDocumentService
{
    private const int MaxDocuments = 60;

    public IncomeDocumentService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<IncomeDocumentModel> Create(Guid taxReturnId, IncomeDocumentWriteModel model)
    {
        model.Validate();
        ThrowIfInvalid(model);

        var entity = await LoadOwned(taxReturnId);
        if (entity.IncomeDocumentList.Count >= MaxDocuments)
            ModelErrorCollection.ThrowError($"A return can hold at most {MaxDocuments} income documents.");
        var filer = FindFiler(entity, model.FilerRole);

        var document = new DbEntity.IncomeDocument { TaxReturnId = entity.Id, FilerId = filer.Id };
        Apply(document, model);

        _context.IncomeDocument.Add(document);
        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return document.ToModel(filer.Role);
    }

    public async Task<IncomeDocumentModel> Update(Guid taxReturnId, Guid incomeDocumentId, IncomeDocumentWriteModel model)
    {
        model.Validate();
        ThrowIfInvalid(model);

        var entity = await LoadOwned(taxReturnId);
        var document = entity.IncomeDocumentList.FirstOrDefault(d => d.Id == incomeDocumentId)
                       ?? throw new EntityNotFoundException(nameof(_context.IncomeDocument));
        var filer = entity.FilerList.First(f => f.Id == document.FilerId);

        if (model.FilerRole != filer.Role)
            ModelErrorCollection.ThrowError("A document cannot be moved to the other filer. Delete it and enter a new one.");
        if (model.Kind != document.Kind)
            ModelErrorCollection.ThrowError("A document cannot change its form type. Delete it and enter a new one.");

        Apply(document, model);
        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return document.ToModel(filer.Role);
    }

    public async Task Delete(Guid taxReturnId, Guid incomeDocumentId)
    {
        var entity = await LoadOwned(taxReturnId);
        var document = entity.IncomeDocumentList.FirstOrDefault(d => d.Id == incomeDocumentId)
                       ?? throw new EntityNotFoundException(nameof(_context.IncomeDocument));

        _context.IncomeDocument.Remove(document);
        MarkEdited(entity);
        await _context.SaveChangesAsync();
    }

    private static DbEntity.Filer FindFiler(DbEntity.TaxReturn entity, FilerRoleConstants role)
    {
        var filer = entity.FilerList.FirstOrDefault(f => f.Role == role);
        if (filer is null)
            ModelErrorCollection.ThrowError("Enter the filers before their income documents.");
        return filer!;
    }

    /// <summary>Stores only the boxes of the document's kind; everything else stays zero.</summary>
    private static void Apply(DbEntity.IncomeDocument document, IncomeDocumentWriteModel model)
    {
        document.Kind = model.Kind;
        document.PayerName = model.PayerName;
        document.FederalTaxWithheld = model.FederalTaxWithheld;

        var interest = model.Kind == IncomeDocumentKindConstants.Interest;
        var dividends = model.Kind == IncomeDocumentKindConstants.Dividends;
        var socialSecurity = model.Kind == IncomeDocumentKindConstants.SocialSecurity;
        var retirement = model.Kind == IncomeDocumentKindConstants.Retirement;
        var unemployment = model.Kind == IncomeDocumentKindConstants.Unemployment;
        var sale = model.Kind == IncomeDocumentKindConstants.Sale;

        document.TaxableInterest = interest ? model.TaxableInterest : 0m;
        document.TaxExemptInterest = interest ? model.TaxExemptInterest : 0m;
        document.EarlyWithdrawalPenalty = interest ? model.EarlyWithdrawalPenalty : 0m;
        document.OrdinaryDividends = dividends ? model.OrdinaryDividends : 0m;
        document.QualifiedDividends = dividends ? model.QualifiedDividends : 0m;
        document.CapitalGainDistributions = dividends ? model.CapitalGainDistributions : 0m;
        document.NetBenefits = socialSecurity ? model.NetBenefits : 0m;
        document.IsIra = retirement && model.IsIra;
        document.GrossDistribution = retirement ? model.GrossDistribution : 0m;
        document.TaxableAmount = retirement ? model.TaxableAmount : 0m;
        document.DistributionCode = retirement ? model.DistributionCode : RetirementDistributionCodeConstants.Unknown;
        document.UnemploymentAmount = unemployment ? model.UnemploymentAmount : 0m;
        document.Proceeds = sale ? model.Proceeds : 0m;
        document.CostBasis = sale ? model.CostBasis : 0m;
        document.IsLongTerm = sale && model.IsLongTerm;
        document.BasisReportedToIrs = !sale || model.BasisReportedToIrs;
        document.HasAdjustments = sale && model.HasAdjustments;
    }

    /// <summary>The gate rows for documents plus the sanity checks the wizard shows inline.</summary>
    internal static void ThrowIfInvalid(IncomeDocumentWriteModel model)
    {
        switch (model.Kind)
        {
            case IncomeDocumentKindConstants.Interest:
                break;

            case IncomeDocumentKindConstants.Dividends:
                if (model.Section199ADividends > 0) Stop(GateReasonConstants.ReitDividends);
                if (model.ForeignTaxPaid > 0) Stop(GateReasonConstants.ForeignTaxCredit);
                if (model.QualifiedDividends > model.OrdinaryDividends)
                    ModelErrorCollection.ThrowError("Box 1b (qualified dividends) cannot be more than box 1a (ordinary dividends).");
                break;

            case IncomeDocumentKindConstants.SocialSecurity:
                if (model.IncludesPriorYearLumpSum) Stop(GateReasonConstants.IncomeDocumentBox);
                if (model.NetBenefits <= 0)
                    ModelErrorCollection.ThrowError("Enter the net benefits from box 5 of the SSA-1099.");
                break;

            case IncomeDocumentKindConstants.Retirement:
                if (model.DistributionCode == RetirementDistributionCodeConstants.Unknown)
                    ModelErrorCollection.ThrowError("Choose the distribution code from box 7 of the 1099-R.");
                if (model.TaxableAmount > model.GrossDistribution)
                    ModelErrorCollection.ThrowError("Box 2a (taxable amount) cannot be more than box 1 (gross distribution).");
                break;

            case IncomeDocumentKindConstants.Unemployment:
                break;

            case IncomeDocumentKindConstants.Sale:
                if (!model.BasisReportedToIrs || model.HasAdjustments) Stop(GateReasonConstants.CapitalGainsNeedForm8949);
                break;

            default:
                ModelErrorCollection.ThrowError("Choose the form this income is reported on.");
                break;
        }
    }

    private static void Stop(GateReasonConstants reason)
    {
        var stop = reason.ToStop();
        ModelErrorCollection.ThrowError($"{stop.Title}: {stop.FormsNeeded}.");
    }
}
