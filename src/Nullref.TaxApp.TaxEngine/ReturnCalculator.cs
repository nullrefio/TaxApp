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
        new AdditionalMedicareTaxStep(),
        new TotalTaxStep(),
        new ExcessSocialSecurityStep(),
        new PaymentsStep(),
    ];

    public static ReturnWorksheet Calculate(ReturnInput input, TaxYearRules rules)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(rules);

        if (input.TaxYear != rules.TaxYear)
            throw new ReturnInputException($"Return is for {input.TaxYear} but the rules are for {rules.TaxYear}.");

        EnsureSupported(input, rules);

        var sheet = new ReturnWorksheet();
        foreach (var step in Steps)
            step.Apply(sheet, input, rules);

        return sheet;
    }

    /// <summary>Stops anything the engine cannot compute correctly: the W-2 gate checks, repeated as a backstop to the wizard.</summary>
    internal static void EnsureSupported(ReturnInput input, TaxYearRules rules)
    {
        var expectedFilers = input.FilingStatus switch
        {
            FilingStatusConstants.Single or FilingStatusConstants.HeadOfHousehold => 1,
            FilingStatusConstants.MarriedFilingJointly => 2,
            _ => throw new ReturnInputException($"Filing status {input.FilingStatus} is not supported.")
        };

        if (input.Filers.Count != expectedFilers)
            throw new ReturnInputException($"{input.FilingStatus} needs {expectedFilers} filer(s) but {input.Filers.Count} were given.");

        if (input.Filers.Any(f => f.CanBeClaimedAsDependent) && input.FilingStatus != FilingStatusConstants.Single)
            throw new RuleNotSupportedException(GateReasonConstants.ClaimableAsDependent,
                "Someone who can be claimed as a dependent is supported only when filing as single.");
        if (input.EstimatedPayments < 0 || input.Filers.Any(f => f.EducatorExpenses < 0))
            throw new ReturnInputException("Amounts cannot be negative.");

        var roles = input.Filers.Select(f => f.Role).ToHashSet();
        foreach (var w2 in input.W2s)
        {
            if (!roles.Contains(w2.FilerRole))
                throw new ReturnInputException($"A W-2 belongs to the {w2.FilerRole} filer, who is not on this return.");
            if (w2.Box6MedicareTaxWithheld > 0 && w2.Box5MedicareWages <= 0)
                throw new ReturnInputException("A W-2 shows Medicare tax withheld (box 6) but no Medicare wages (box 5).");
        }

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
                if (!rules.Box12.IsAllowed(entry.Code))
                    throw new RuleNotSupportedException(GateReasonConstants.Box12CodeNotAllowed,
                        $"W-2 box 12 code {entry.Code} is not supported.");
            }
        }
    }
}
