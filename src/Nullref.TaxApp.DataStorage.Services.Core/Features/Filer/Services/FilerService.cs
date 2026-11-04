using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Filer.Services;

public interface IFilerService
{
    /// <summary>Replaces the return's filers: the primary filer, plus a spouse when the status is married filing jointly.</summary>
    [CommandMethod]
    Task<ListItemsModel<FilerModel>> Update(Guid taxReturnId, UpdateFilersModel model);
}

[ScopedLifetime]
public class FilerService : ReturnServiceBase, IFilerService
{
    public FilerService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<ListItemsModel<FilerModel>> Update(Guid taxReturnId, UpdateFilersModel model)
    {
        model.Validate();

        var entity = await LoadOwned(taxReturnId);

        if (entity.FilingStatus == FilingStatusConstants.Unknown)
            ModelErrorCollection.ThrowError("Choose a filing status before entering the filers.");

        var wantSpouse = entity.FilingStatus == FilingStatusConstants.MarriedFilingJointly;
        var roles = model.Filers.Select(f => f.Role).ToList();
        var expected = wantSpouse
            ? new[] { FilerRoleConstants.Primary, FilerRoleConstants.Spouse }
            : [FilerRoleConstants.Primary];

        if (roles.Count != expected.Length || !expected.All(roles.Contains))
            ModelErrorCollection.ThrowError(wantSpouse
                ? "A joint return needs a primary filer and a spouse."
                : "This filing status needs one filer.");

        if (entity.FilingStatus != FilingStatusConstants.Single && model.Filers.Any(f => f.CanBeClaimedAsDependent))
            ModelErrorCollection.ThrowError("Someone who can be claimed as a dependent can only file as single here. Other filing statuses need a different return.");

        foreach (var item in model.Filers)
        {
            var filer = entity.FilerList.FirstOrDefault(f => f.Role == item.Role);
            if (filer is null)
            {
                filer = new DbEntity.Filer { TaxReturnId = entity.Id, Role = item.Role };
                entity.FilerList.Add(filer);
                _context.Filer.Add(filer);
            }

            filer.FirstName = item.FirstName;
            filer.LastName = item.LastName;
            filer.DateOfBirth = item.DateOfBirth.AsUtcDate();
            filer.IsBlind = item.IsBlind;
            filer.CanBeClaimedAsDependent = item.CanBeClaimedAsDependent;
            filer.IsEligibleEducator = item.IsEligibleEducator;
            filer.EducatorExpenses = item.IsEligibleEducator ? item.EducatorExpenses : 0m;
            filer.Occupation = item.Occupation.EmptyIsNull();

            if (!string.IsNullOrEmpty(item.Ssn))
            {
                filer.SsnEncrypted = EncryptSsn(item.Ssn, out var last4);
                filer.SsnLast4 = last4;
            }
        }

        // A spouse left over from an earlier joint status goes, with their W-2.
        if (!wantSpouse)
            RemoveFiler(entity, entity.FilerList.FirstOrDefault(f => f.Role == FilerRoleConstants.Spouse));

        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return entity.FilerList.OrderBy(f => f.Role).Select(f => f.ToModel()).ToList().ToListModel(new SearchCriteriaModel());
    }
}
