using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.W2.Services;

public interface IW2Service
{
    [CommandMethod]
    Task<W2Model> Create(Guid taxReturnId, W2WriteModel model);

    [CommandMethod]
    Task<W2Model> Update(Guid taxReturnId, Guid w2Id, W2WriteModel model);

    [CommandMethod]
    Task Delete(Guid taxReturnId, Guid w2Id);
}

/// <summary>
/// W-2 entry. The gate's W-2 checks run here: allocated tips, dependent care benefits, statutory employee and
/// unsupported box 12 codes stop the entry with the reason, so the wizard never holds a W-2 the engine would refuse.
/// </summary>
[ScopedLifetime]
public class W2Service : ReturnServiceBase, IW2Service
{
    public W2Service(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<W2Model> Create(Guid taxReturnId, W2WriteModel model)
    {
        model.Validate();
        ThrowIfStopped(model);

        var entity = await LoadOwned(taxReturnId);
        var filer = FindFiler(entity, model.FilerRole);

        if (entity.W2List.Any(w => w.FilerId == filer.Id))
            throw new EntityExistsException("This filer already has a W-2. Edit it instead.");

        var w2 = new DbEntity.W2 { TaxReturnId = entity.Id, FilerId = filer.Id };
        Apply(w2, model);

        _context.W2.Add(w2);
        _context.W2Box12Entry.AddRange(w2.W2Box12EntryList);
        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return w2.ToModel(filer.Role);
    }

    public async Task<W2Model> Update(Guid taxReturnId, Guid w2Id, W2WriteModel model)
    {
        model.Validate();
        ThrowIfStopped(model);

        var entity = await LoadOwned(taxReturnId);
        var w2 = entity.W2List.FirstOrDefault(w => w.Id == w2Id) ?? throw new EntityNotFoundException(nameof(_context.W2));
        var filer = entity.FilerList.First(f => f.Id == w2.FilerId);

        if (model.FilerRole != filer.Role)
            ModelErrorCollection.ThrowError("A W-2 cannot be moved to the other filer. Delete it and enter a new one.");

        _context.W2Box12Entry.RemoveRange(w2.W2Box12EntryList);
        w2.W2Box12EntryList.Clear();
        Apply(w2, model);
        _context.W2Box12Entry.AddRange(w2.W2Box12EntryList);

        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return w2.ToModel(filer.Role);
    }

    public async Task Delete(Guid taxReturnId, Guid w2Id)
    {
        var entity = await LoadOwned(taxReturnId);
        var w2 = entity.W2List.FirstOrDefault(w => w.Id == w2Id) ?? throw new EntityNotFoundException(nameof(_context.W2));

        _context.W2Box12Entry.RemoveRange(w2.W2Box12EntryList);
        _context.W2.Remove(w2);
        MarkEdited(entity);
        await _context.SaveChangesAsync();
    }

    private static DbEntity.Filer FindFiler(DbEntity.TaxReturn entity, FilerRoleConstants role)
    {
        var filer = entity.FilerList.FirstOrDefault(f => f.Role == role);
        if (filer is null)
            ModelErrorCollection.ThrowError("Enter the filers before their W-2s.");
        return filer!;
    }

    private static void Apply(DbEntity.W2 w2, W2WriteModel model)
    {
        w2.EmployerName = model.EmployerName;
        w2.EmployerEin = model.EmployerEin.EmptyIsNull();
        w2.Box1Wages = model.Box1Wages;
        w2.Box2FederalTaxWithheld = model.Box2FederalTaxWithheld;
        w2.Box3SocialSecurityWages = model.Box3SocialSecurityWages;
        w2.Box4SocialSecurityTaxWithheld = model.Box4SocialSecurityTaxWithheld;
        w2.Box5MedicareWages = model.Box5MedicareWages;
        w2.Box6MedicareTaxWithheld = model.Box6MedicareTaxWithheld;
        w2.Box7SocialSecurityTips = model.Box7SocialSecurityTips;
        w2.Box8AllocatedTips = model.Box8AllocatedTips;
        w2.Box10DependentCareBenefits = model.Box10DependentCareBenefits;
        w2.IsStatutoryEmployee = model.IsStatutoryEmployee;
        w2.Box14bOccupationCode = model.Box14bOccupationCode.EmptyIsNull();

        foreach (var entry in model.Box12Entries)
            w2.W2Box12EntryList.Add(new DbEntity.W2Box12Entry { W2Id = w2.Id, Code = entry.Code, Amount = entry.Amount });
    }

    /// <summary>The W-2 rows of the eligibility gate, plus the inline sanity checks the wizard shows.</summary>
    internal static void ThrowIfStopped(W2WriteModel model)
    {
        if (model.Box8AllocatedTips > 0) Stop(GateReasonConstants.W2AllocatedTips);
        if (model.Box10DependentCareBenefits > 0) Stop(GateReasonConstants.W2DependentCareBenefits);
        if (model.IsStatutoryEmployee) Stop(GateReasonConstants.W2StatutoryEmployee);
        if (model.Box12Entries.Any(e => e.Code is not (Box12CodeConstants.TP or Box12CodeConstants.TT)))
            Stop(GateReasonConstants.Box12CodeNotAllowed);

        if (model.Box2FederalTaxWithheld > model.Box1Wages)
            ModelErrorCollection.ThrowError("Box 2 (federal tax withheld) cannot be more than box 1 (wages).");

        if (model.Box12Entries.Any(e => e.Code == Box12CodeConstants.TP) && string.IsNullOrWhiteSpace(model.Box14bOccupationCode))
            ModelErrorCollection.ThrowError("A W-2 with box 12 code TP needs the tipped occupation code from box 14b.");
    }

    private static void Stop(GateReasonConstants reason)
    {
        var stop = reason.ToStop();
        ModelErrorCollection.ThrowError($"{stop.Title}: {stop.FormsNeeded}.");
    }
}
