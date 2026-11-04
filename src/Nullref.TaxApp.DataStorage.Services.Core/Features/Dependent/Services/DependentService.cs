using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Dependent.Services;

public interface IDependentService
{
    [CommandMethod]
    Task<DependentModel> Create(Guid taxReturnId, DependentWriteModel model);

    [CommandMethod]
    Task<DependentModel> Update(Guid taxReturnId, Guid dependentId, DependentWriteModel model);

    [CommandMethod]
    Task Delete(Guid taxReturnId, Guid dependentId);
}

[ScopedLifetime]
public class DependentService : ReturnServiceBase, IDependentService
{
    private const int MaxDependents = 20;

    public DependentService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<DependentModel> Create(Guid taxReturnId, DependentWriteModel model)
    {
        model.Validate();

        var entity = await LoadOwned(taxReturnId);
        if (entity.DependentList.Count >= MaxDependents)
            throw new Nullref.Common.ModelBases.Exceptions.EntityInUseException($"A return can list up to {MaxDependents} dependents.");

        var dependent = new DbEntity.Dependent { TaxReturnId = entity.Id };
        Apply(dependent, model);

        _context.Dependent.Add(dependent);
        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return dependent.ToModel();
    }

    public async Task<DependentModel> Update(Guid taxReturnId, Guid dependentId, DependentWriteModel model)
    {
        model.Validate();

        var entity = await LoadOwned(taxReturnId);
        var dependent = entity.DependentList.FirstOrDefault(d => d.Id == dependentId)
                        ?? throw new Nullref.Common.ModelBases.Exceptions.EntityNotFoundException(nameof(_context.Dependent));

        Apply(dependent, model);
        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return dependent.ToModel();
    }

    public async Task Delete(Guid taxReturnId, Guid dependentId)
    {
        var entity = await LoadOwned(taxReturnId);
        var dependent = entity.DependentList.FirstOrDefault(d => d.Id == dependentId)
                        ?? throw new Nullref.Common.ModelBases.Exceptions.EntityNotFoundException(nameof(_context.Dependent));

        _context.Dependent.Remove(dependent);
        MarkEdited(entity);
        await _context.SaveChangesAsync();
    }

    private void Apply(DbEntity.Dependent dependent, DependentWriteModel model)
    {
        dependent.FirstName = model.FirstName;
        dependent.LastName = model.LastName ?? string.Empty;
        dependent.DateOfBirth = model.DateOfBirth.AsUtcDate();
        dependent.Relationship = model.Relationship;
        dependent.MonthsLivedWithFiler = model.MonthsLivedWithFiler;
        dependent.HasWorkValidSsn = model.HasWorkValidSsn;
        dependent.IsFullTimeStudent = model.IsFullTimeStudent;
        dependent.IsPermanentlyDisabled = model.IsPermanentlyDisabled;
        dependent.CouldBeClaimedByOther = model.CouldBeClaimedByOther;
        dependent.EducationExpenses = model.EducationExpenses;
        dependent.EducationTaxFreeAssistance = model.EducationTaxFreeAssistance;
        dependent.EducationClaimsAotc = model.EducationClaimsAotc;
        dependent.DependentCareExpenses = model.DependentCareExpenses;

        if (!string.IsNullOrEmpty(model.Ssn))
        {
            dependent.SsnEncrypted = EncryptSsn(model.Ssn, out var last4);
            dependent.SsnLast4 = last4;
        }
    }
}
