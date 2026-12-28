using Nullref.TaxApp.TaxEngine.Rules;

namespace Nullref.TaxApp.TaxEngine;

/// <summary>
/// The IRS Tax Table, generated from the rate schedule: the table's tax for a row is the schedule
/// applied to the row's midpoint and rounded to whole dollars. Used below the table's maximum
/// income; the schedule itself is used at and above it.
/// </summary>
public static class TaxTable
{
    public sealed record Row(decimal From, decimal ToExclusive, decimal Tax)
    {
        public decimal Midpoint => (From + ToExclusive) / 2m;
    }

    /// <summary>The tax on <paramref name="taxableIncome"/> (whole dollars), by table or by schedule, with the method used.</summary>
    public static (decimal Tax, string Method) Compute(decimal taxableIncome, FilingStatusConstants status, TaxYearRules rules)
    {
        if (taxableIncome < 0) throw new ArgumentOutOfRangeException(nameof(taxableIncome));

        if (taxableIncome >= rules.TaxTable.MaxIncome)
        {
            var tax = Round(Schedule(taxableIncome, status, rules));
            return (tax, "Tax Rate Schedule");
        }

        var row = FindRow(taxableIncome, rules.TaxTable);
        var rowTax = Round(Schedule(row.Midpoint, status, rules));
        return (rowTax, $"Tax Table row ${row.From:N0} to under ${row.ToExclusive:N0}, tax on the row midpoint ${row.Midpoint:N2}");
    }

    /// <summary>Every row of the table for a filing status, for comparison with the published table.</summary>
    public static IEnumerable<Row> GenerateRows(FilingStatusConstants status, TaxYearRules rules)
    {
        var table = rules.TaxTable;
        decimal from = 0;
        foreach (var edge in table.SpecialRowEdges)
        {
            yield return MakeRow(from, edge, status, rules);
            from = edge;
        }

        while (from < table.FineRowUpTo)
        {
            yield return MakeRow(from, from + table.FineRowWidth, status, rules);
            from += table.FineRowWidth;
        }

        while (from < table.MaxIncome)
        {
            yield return MakeRow(from, from + table.RowWidth, status, rules);
            from += table.RowWidth;
        }
    }

    internal static Row FindRow(decimal taxableIncome, TaxTableRules table)
    {
        var income = Math.Floor(taxableIncome);
        decimal from = 0;
        foreach (var edge in table.SpecialRowEdges)
        {
            if (income < edge) return new Row(from, edge, 0);
            from = edge;
        }

        if (income < table.FineRowUpTo)
        {
            var lo = from + Math.Floor((income - from) / table.FineRowWidth) * table.FineRowWidth;
            return new Row(lo, lo + table.FineRowWidth, 0);
        }

        var start = table.FineRowUpTo + Math.Floor((income - table.FineRowUpTo) / table.RowWidth) * table.RowWidth;
        return new Row(start, start + table.RowWidth, 0);
    }

    private static Row MakeRow(decimal from, decimal to, FilingStatusConstants status, TaxYearRules rules)
    {
        var row = new Row(from, to, 0);
        return row with { Tax = Round(Schedule(row.Midpoint, status, rules)) };
    }

    /// <summary>The tax rate schedule applied to an income, unrounded.</summary>
    public static decimal Schedule(decimal income, FilingStatusConstants status, TaxYearRules rules)
    {
        var bracketKey = status == FilingStatusConstants.QualifyingSurvivingSpouse
            ? FilingStatusConstants.MarriedFilingJointly.ToString()
            : status.ToString();
        if (!rules.Brackets.TryGetValue(bracketKey, out var brackets))
            throw new ReturnInputException($"No tax brackets for filing status {status}.");

        decimal tax = 0;
        decimal lower = 0;
        foreach (var bracket in brackets)
        {
            if (bracket.UpTo is null || income <= bracket.UpTo.Value)
                return tax + (income - lower) * bracket.Rate;

            tax += (bracket.UpTo.Value - lower) * bracket.Rate;
            lower = bracket.UpTo.Value;
        }

        return tax;
    }

    private static decimal Round(decimal amount) => Math.Round(amount, 0, MidpointRounding.AwayFromZero);
}
