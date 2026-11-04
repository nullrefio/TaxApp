using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Services;

/// <summary>
/// Shared by every service that works inside one return. A return belongs to exactly one account: it is loaded
/// where <c>UserAccountId</c> is the caller, so someone else's return is a 404 and its existence stays private.
/// </summary>
public abstract class ReturnServiceBase : ServiceBase
{
    protected ReturnServiceBase(IServiceConfiguration serviceConfiguration) : base(serviceConfiguration)
    {
    }

    /// <summary>The caller's return with all children, tracked for update.</summary>
    protected Task<DbEntity.TaxReturn> LoadOwned(Guid taxReturnId)
        => _context.TaxReturn
            .OwnedBy(_userContextService.UserId)
            .Where(x => x.Id == taxReturnId)
            .WithTaxReturnIncludes()
            .FirstOrDefaultAsync()
            .ThrowIfNotFoundAsync(nameof(_context.TaxReturn));

    /// <summary>Any change to inputs puts the return back to draft. The saved calculation goes stale on its own through its input hash.</summary>
    protected static void MarkEdited(DbEntity.TaxReturn taxReturn) => taxReturn.Status = TaxReturnStatusConstants.Draft;

    /// <summary>Encrypts a social security number for storage and returns the last four digits that models may show.</summary>
    protected string EncryptSsn(string ssn, out string last4)
    {
        var digits = ssn.DigitsOnly();
        last4 = digits[^4..];
        return _secretProtector.Protect(digits);
    }

    /// <summary>Removes a filer and the W-2s and income documents that belong to them.</summary>
    protected void RemoveFiler(DbEntity.TaxReturn entity, DbEntity.Filer? filer)
    {
        if (filer is null) return;

        foreach (var w2 in entity.W2List.Where(w => w.FilerId == filer.Id).ToList())
        {
            _context.W2Box12Entry.RemoveRange(w2.W2Box12EntryList);
            _context.W2.Remove(w2);
        }

        foreach (var document in entity.IncomeDocumentList.Where(d => d.FilerId == filer.Id).ToList())
            _context.IncomeDocument.Remove(document);

        _context.Filer.Remove(filer);
    }
}
