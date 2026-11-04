using NodaTime;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

public static class ReturnQueryExtensions
{
    public static IQueryable<DbEntity.TaxReturn> OwnedBy(this IQueryable<DbEntity.TaxReturn> query, Guid accountId)
        => query.Where(x => x.UserAccountId == accountId);

    /// <summary>The return with everything the editor and the engine need.</summary>
    public static IQueryable<DbEntity.TaxReturn> WithTaxReturnIncludes(this IQueryable<DbEntity.TaxReturn> query)
        => query
            .AsSplitQuery()
            .Include(x => x.FilerList)
            .Include(x => x.DependentList)
            .Include(x => x.W2List).ThenInclude(w => w.W2Box12EntryList)
            .Include(x => x.IncomeDocumentList);

    public static IQueryable<DbEntity.TaxReturn> WithDeletionIncludes(this IQueryable<DbEntity.TaxReturn> query)
        => query.WithTaxReturnIncludes().Include(x => x.ReturnCalculationList);

    /// <summary>
    /// Marks returns and every row below them for deletion. ContextBase forces Restrict on all foreign keys, so the
    /// children are removed explicitly; EF orders the deletes by dependency when the caller saves once.
    /// </summary>
    public static void RemoveReturnTrees(this DataContext context, IEnumerable<DbEntity.TaxReturn> returns)
    {
        foreach (var taxReturn in returns)
        {
            foreach (var w2 in taxReturn.W2List)
                context.W2Box12Entry.RemoveRange(w2.W2Box12EntryList);

            context.W2.RemoveRange(taxReturn.W2List);
            context.IncomeDocument.RemoveRange(taxReturn.IncomeDocumentList);
            context.Dependent.RemoveRange(taxReturn.DependentList);
            context.Filer.RemoveRange(taxReturn.FilerList);
            context.ReturnCalculation.RemoveRange(taxReturn.ReturnCalculationList);
            context.TaxReturn.Remove(taxReturn);
        }
    }

    public static DateTime AsUtcDate(this LocalDate date)
        => new(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);

    public static LocalDate AsLocalDate(this DateTime date)
        => new(date.Year, date.Month, date.Day);

    public static DateOnly AsDateOnly(this DateTime date) => new(date.Year, date.Month, date.Day);

    /// <summary>Digits only, the way an SSN is stored before encryption.</summary>
    public static string DigitsOnly(this string value) => new(value.Where(char.IsDigit).ToArray());
}
