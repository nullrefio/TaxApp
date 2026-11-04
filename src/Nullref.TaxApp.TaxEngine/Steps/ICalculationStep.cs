using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>
/// One small step of the calculation. Fills a few lines from earlier lines, the input and the year's
/// rules. A step never reads a line that a later step writes.
/// </summary>
public interface ICalculationStep
{
    string Name { get; }

    void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules);
}
