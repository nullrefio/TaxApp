using System.Reflection;
using Nullref.TaxApp.TaxEngine.Steps;

namespace Nullref.TaxApp.TaxEngine.Tests;

/// <summary>
/// Compares the engine with the tables printed in the final Instructions for Form 1040 (2025). The two CSV files
/// were extracted from i1040gi.pdf by a script, row by row: they are the IRS's numbers, not values copied from the engine.
/// </summary>
public class PublishedTables2025Tests
{
    private static readonly TaxYearRules Rules2025 = new TaxYearRulesProvider().Get(2025);

    private static List<int[]> Rows(string file)
    {
        var assembly = typeof(PublishedTables2025Tests).Assembly;
        var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith(file, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim().Split(',').Select(int.Parse).ToArray()).ToList();
    }

    [Fact]
    public void Rules_are_final_and_for_2025()
    {
        Assert.Equal(2025, Rules2025.TaxYear);
        Assert.Equal("final", Rules2025.Status);
    }

    [Fact]
    public void Tax_Table_matches_the_published_2025_table_row_by_row()
    {
        var rows = Rows("taxtable2025.csv");
        Assert.True(rows.Count > 2000);
        var mismatches = new List<string>();
        foreach (var r in rows)
        {
            var income = (r[0] + r[1]) / 2m;
            var expected = new (FilingStatusConstants Status, int Tax)[]
            {
                (FilingStatusConstants.Single, r[2]),
                (FilingStatusConstants.MarriedFilingJointly, r[3]),
                (FilingStatusConstants.HeadOfHousehold, r[5]),
            };
            foreach (var (status, tax) in expected)
            {
                var actual = TaxTable.Compute(income, status, Rules2025).Tax;
                if (actual != tax) mismatches.Add($"{status} {r[0]}-{r[1]}: published {tax}, engine {actual}");
            }
        }

        Assert.True(mismatches.Count == 0, string.Join(Environment.NewLine, mismatches.Take(20)));
    }

    [Fact]
    public void Earned_Income_Credit_matches_the_published_2025_EIC_Table_row_by_row()
    {
        var rows = Rows("eic2025.csv");
        Assert.True(rows.Count > 1000);
        var mismatches = new List<string>();
        foreach (var r in rows)
        {
            for (var children = 0; children <= 3; children++)
            {
                var single = EarnedIncomeCreditStep.TableCredit(r[0], children, FilingStatusConstants.Single, Rules2025);
                var joint = EarnedIncomeCreditStep.TableCredit(r[0], children, FilingStatusConstants.MarriedFilingJointly, Rules2025);
                if (single != r[2 + children]) mismatches.Add($"single {children} children {r[0]}-{r[1]}: published {r[2 + children]}, engine {single}");
                if (joint != r[6 + children]) mismatches.Add($"joint {children} children {r[0]}-{r[1]}: published {r[6 + children]}, engine {joint}");
            }
        }

        Assert.True(mismatches.Count == 0, $"{mismatches.Count} mismatches:{Environment.NewLine}" + string.Join(Environment.NewLine, mismatches.Take(20)));
    }
}
