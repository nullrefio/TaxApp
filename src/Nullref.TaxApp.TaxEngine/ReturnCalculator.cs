using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Steps;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine;

/// <summary>
/// The calculation engine: a pure function from a return and a year's rules to a worksheet. The same
/// input and rules always give the same output, so it needs no mocks or database to test.
/// </summary>
public static class ReturnCalculator
{
    /// <summary>The steps in the order they run. A step only reads lines written by steps before it.</summary>
    public static IReadOnlyList<ICalculationStep> Steps { get; } =
    [
        new IncomeStep(),
        new StandardDeductionStep(),
        new Schedule1AStep(),
        new CharitableStep(),
        new TaxableIncomeStep(),
        new TaxStep(),
        new Schedule8812Step(),
        new TotalTaxStep(),
        new PaymentsStep(),
    ];

    public static ReturnWorksheet Calculate(ReturnInput input, TaxYearRules rules)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(rules);

        if (input.TaxYear != rules.TaxYear)
            throw new ReturnInputException($"Return is for {input.TaxYear} but the rules are for {rules.TaxYear}.");

        EnsureSupported(input);

        var sheet = new ReturnWorksheet();
        foreach (var step in Steps)
            step.Apply(sheet, input, rules);

        return sheet;
    }

    /// <summary>Stops anything the engine cannot compute correctly: the W-2 gate checks, repeated as a backstop to the wizard.</summary>
    internal static void EnsureSupported(ReturnInput input)
    {
        var expectedFilers = input.FilingStatus switch
        {
            FilingStatusConstants.Single or FilingStatusConstants.HeadOfHousehold => 1,
            FilingStatusConstants.MarriedFilingJointly => 2,
            _ => throw new ReturnInputException($"Filing status {input.FilingStatus} is not supported.")
        };

        if (input.Filers.Count != expectedFilers)
            throw new ReturnInputException($"{input.FilingStatus} needs {expectedFilers} filer(s) but {input.Filers.Count} were given.");

        if (input.W2s.Count > expectedFilers)
            throw new RuleNotSupportedException(GateReasonConstants.MultipleW2PerPerson, "More than one W-2 per person needs Schedule 3.");

        if (input.W2s.GroupBy(w => w.FilerRole).Any(g => g.Count() > 1))
            throw new RuleNotSupportedException(GateReasonConstants.MultipleW2PerPerson, "More than one W-2 per person needs Schedule 3.");

        foreach (var w2 in input.W2s)
        {
            if (w2.Box8AllocatedTips > 0)
                throw new RuleNotSupportedException(GateReasonConstants.W2AllocatedTips, "W-2 box 8 allocated tips need Form 4137.");
            if (w2.Box10DependentCareBenefits > 0)
                throw new RuleNotSupportedException(GateReasonConstants.W2DependentCareBenefits, "W-2 box 10 dependent care benefits need Form 2441.");
            if (w2.IsStatutoryEmployee)
                throw new RuleNotSupportedException(GateReasonConstants.W2StatutoryEmployee, "A statutory employee W-2 needs Schedule C.");

            foreach (var entry in w2.Box12Entries)
            {
                if (entry.Code is not (Box12CodeConstants.TP or Box12CodeConstants.TT))
                    throw new RuleNotSupportedException(GateReasonConstants.Box12CodeNotAllowed,
                        $"W-2 box 12 code {entry.Code} is not supported.");
            }
        }
    }
}
