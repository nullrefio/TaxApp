using Nullref.Common.ModelBases.Exceptions;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;

public interface ITaxReturnService
{
    [QueryMethod]
    Task<ListItemsModel<TaxReturnListModel>> Get();

    [QueryMethod]
    Task<TaxReturnModel> Find(Guid taxReturnId);

    [CommandMethod]
    Task<TaxReturnModel> Create(CreateTaxReturnModel model);

    [CommandMethod]
    Task<TaxReturnModel> Update(Guid taxReturnId, UpdateTaxReturnModel model);

    [CommandMethod]
    Task Delete(Guid taxReturnId);
}

/// <summary>The saved returns of the signed-in account. One per tax year.</summary>
[ScopedLifetime]
public class TaxReturnService : ReturnServiceBase, ITaxReturnService
{
    public TaxReturnService(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    public async Task<ListItemsModel<TaxReturnListModel>> Get()
    {
        var entities = await _context.TaxReturn
            .AsNoTracking()
            .OwnedBy(_userContextService.UserId)
            .OrderByDescending(x => x.TaxYear)
            .ToListAsync();

        return entities.Select(x => x.ToListModel()).ToList().ToListModel(new SearchCriteriaModel());
    }

    public async Task<TaxReturnModel> Find(Guid taxReturnId)
    {
        var entity = await _context.TaxReturn
            .AsNoTracking()
            .OwnedBy(_userContextService.UserId)
            .Where(x => x.Id == taxReturnId)
            .WithTaxReturnIncludes()
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.TaxReturn));

        return entity.ToModel();
    }

    public async Task<TaxReturnModel> Create(CreateTaxReturnModel model)
    {
        model.Validate();

        var accountId = _userContextService.UserId;
        if (await _context.TaxReturn.AsNoTracking().AnyAsync(x => x.UserAccountId == accountId && x.TaxYear == model.TaxYear))
            throw new EntityExistsException($"You already have a {model.TaxYear} return.");

        var entity = new DbEntity.TaxReturn
        {
            UserAccountId = accountId,
            TaxYear = model.TaxYear,
            Status = TaxReturnStatusConstants.Draft,
        };

        _context.TaxReturn.Add(entity);
        await _context.SaveChangesAsync();

        return entity.ToModel();
    }

    public async Task<TaxReturnModel> Update(Guid taxReturnId, UpdateTaxReturnModel model)
    {
        model.Validate();

        if (model.FilingStatus == FilingStatusConstants.Unknown)
            ModelErrorCollection.ThrowError("Choose a filing status.");

        var entity = await LoadOwned(taxReturnId);

        if (model.FilingStatus == FilingStatusConstants.QualifyingSurvivingSpouse
            && model.SpouseYearOfDeath != entity.TaxYear - 1 && model.SpouseYearOfDeath != entity.TaxYear - 2)
            ModelErrorCollection.ThrowError($"A qualifying surviving spouse's spouse must have died in {entity.TaxYear - 2} or {entity.TaxYear - 1}.");

        entity.FilingStatus = model.FilingStatus;
        entity.SpouseYearOfDeath = model.FilingStatus == FilingStatusConstants.QualifyingSurvivingSpouse ? model.SpouseYearOfDeath : null;
        entity.CharitableCashGifts = model.CharitableCashGifts;
        entity.EstimatedPayments = model.EstimatedPayments;
        entity.StudentLoanInterest = model.StudentLoanInterest;
        entity.ShortTermCapitalLossCarryover = model.ShortTermCapitalLossCarryover;
        entity.LongTermCapitalLossCarryover = model.LongTermCapitalLossCarryover;
        entity.AddressLine1 = model.AddressLine1 ?? string.Empty;
        entity.AddressLine2 = model.AddressLine2.EmptyIsNull();
        entity.City = model.City ?? string.Empty;
        entity.State = model.State;
        entity.PostalCode = model.PostalCode ?? string.Empty;

        if (model.ClearBankInfo)
        {
            entity.RoutingNumberEncrypted = null;
            entity.AccountNumberEncrypted = null;
        }
        else if (!string.IsNullOrEmpty(model.RoutingNumber) || !string.IsNullOrEmpty(model.AccountNumber))
        {
            if (string.IsNullOrEmpty(model.RoutingNumber) || string.IsNullOrEmpty(model.AccountNumber))
                ModelErrorCollection.ThrowError("Direct deposit needs both a routing number and an account number.");

            entity.RoutingNumberEncrypted = _secretProtector.Protect(model.RoutingNumber!);
            entity.AccountNumberEncrypted = _secretProtector.Protect(model.AccountNumber!);
        }

        // Only a joint return has a spouse; moving away from joint removes the spouse and that W-2.
        if (model.FilingStatus != FilingStatusConstants.MarriedFilingJointly)
            RemoveFiler(entity, entity.FilerList.FirstOrDefault(f => f.Role == FilerRoleConstants.Spouse));

        MarkEdited(entity);
        await _context.SaveChangesAsync();

        return entity.ToModel();
    }

    public async Task Delete(Guid taxReturnId)
    {
        var entity = await _context.TaxReturn
            .OwnedBy(_userContextService.UserId)
            .Where(x => x.Id == taxReturnId)
            .WithDeletionIncludes()
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.TaxReturn));

        _context.RemoveReturnTrees([entity]);
        await _context.SaveChangesAsync();
    }
}
