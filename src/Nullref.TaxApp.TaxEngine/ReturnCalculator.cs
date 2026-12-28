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
        new HsaStep(),
        new IncomeStep(),
        new StandardDeductionStep(),
        new Schedule1AStep(),
        new CharitableStep(),
        new TaxableIncomeStep(),
        new CapitalLossCarryoverStep(),
        new TaxStep(),
        new DependentCareCreditStep(),
        new EducationCreditStep(),
        new SaversCreditStep(),
        new ExcessSocialSecurityStep(),
        new EarnedIncomeCreditStep(),
        new Schedule8812Step(),
        new AdditionalMedicareTaxStep(),
        new TotalTaxStep(),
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
            FilingStatusConstants.Single or FilingStatusConstants.HeadOfHousehold or FilingStatusConstants.QualifyingSurvivingSpouse => 1,
            FilingStatusConstants.MarriedFilingJointly => 2,
            _ => throw new ReturnInputException($"Filing status {input.FilingStatus} is not supported.")
        };

        if (input.Filers.Count != expectedFilers)
            throw new ReturnInputException($"{input.FilingStatus} needs {expectedFilers} filer(s) but {input.Filers.Count} were given.");

        if (input.FilingStatus == FilingStatusConstants.QualifyingSurvivingSpouse)
        {
            if (input.SpouseYearOfDeath is null
                || input.SpouseYearOfDeath != input.TaxYear - 1 && input.SpouseYearOfDeath != input.TaxYear - 2)
                throw new ReturnInputException(
                    $"A qualifying surviving spouse's spouse must have died in {input.TaxYear - 2} or {input.TaxYear - 1}.");

            if (!input.Dependents.Any(d => d.Relationship is DependentRelationshipConstants.Child
                    or DependentRelationshipConstants.Stepchild or DependentRelationshipConstants.FosterChild))
                throw new ReturnInputException("A qualifying surviving spouse needs a dependent child, stepchild or foster child.");
        }

        if (input.Filers.Any(f => f.CanBeClaimedAsDependent) && input.FilingStatus != FilingStatusConstants.Single)
            throw new RuleNotSupportedException(GateReasonConstants.ClaimableAsDependent,
                "Someone who can be claimed as a dependent is supported only when filing as single.");
        if (input.EstimatedPayments < 0 || input.Filers.Any(f => f.EducatorExpenses < 0))
            throw new ReturnInputException("Amounts cannot be negative.");

        ValidateHsa(input, rules);
        ValidateIncomeDocuments(input, rules);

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

    private static void ValidateIncomeDocuments(ReturnInput input, TaxYearRules rules)
    {
        var docs = input.IncomeDocuments ?? IncomeDocumentsInput.None;
        var roles = input.Filers.Select(f => f.Role).ToHashSet();
        if (docs.Roles.Any(r => !roles.Contains(r)))
            throw new ReturnInputException("An income document belongs to a filer who is not on this return.");

        if (docs.Interest.Any(i => i.TaxableInterest < 0 || i.TaxExemptInterest < 0 || i.EarlyWithdrawalPenalty < 0 || i.FederalTaxWithheld < 0)
            || docs.Dividends.Any(d => d.OrdinaryDividends < 0 || d.QualifiedDividends < 0 || d.CapitalGainDistributions < 0 || d.FederalTaxWithheld < 0)
            || docs.SocialSecurity.Any(s => s.NetBenefits < 0 || s.FederalTaxWithheld < 0)
            || docs.Retirement.Any(r => r.GrossDistribution < 0 || r.TaxableAmount < 0 || r.FederalTaxWithheld < 0)
            || docs.Unemployment.Any(u => u.Amount < 0 || u.FederalTaxWithheld < 0))
            throw new ReturnInputException("Amounts cannot be negative.");

        if (docs.Dividends.Any(d => d.QualifiedDividends > d.OrdinaryDividends))
            throw new ReturnInputException("Qualified dividends (box 1b) cannot be more than ordinary dividends (box 1a).");
        if (docs.Retirement.Any(r => r.TaxableAmount > r.GrossDistribution))
            throw new ReturnInputException("The taxable amount of a retirement distribution (box 2a) cannot be more than the gross distribution (box 1).");
        if (docs.Retirement.Any(r => r.Code == RetirementDistributionCodeConstants.Unknown))
            throw new ReturnInputException("A retirement distribution needs a box 7 code.");

        if (docs.Dividends.Any(d => d.Section199ADividends > 0))
            throw new RuleNotSupportedException(GateReasonConstants.ReitDividends,
                "Section 199A (REIT) dividends in box 5 need Form 8995.");
        if (docs.Dividends.Any(d => d.ForeignTaxPaid > 0))
            throw new RuleNotSupportedException(GateReasonConstants.ForeignTaxCredit,
                "Foreign tax paid in box 7 needs the foreign tax credit.");
        if (docs.SocialSecurity.Any(s => s.IncludesPriorYearLumpSum))
            throw new RuleNotSupportedException(GateReasonConstants.IncomeDocumentBox,
                "A Social Security lump sum for earlier years needs the Publication 915 lump-sum election.");
        if (docs.HasForeignAccountOrTrust)
            throw new RuleNotSupportedException(GateReasonConstants.ForeignAccountOrTrust,
                "A foreign account or trust brings FBAR filing and Schedule B Part III.");

        var investment = docs.Interest.Sum(i => i.TaxableInterest) + docs.Dividends.Sum(d => d.OrdinaryDividends)
            + docs.Dividends.Sum(d => d.CapitalGainDistributions);
        if (investment > rules.InvestmentIncome.DependentInvestmentIncomeLimit && input.Filers.Any(f => f.CanBeClaimedAsDependent))
            throw new RuleNotSupportedException(GateReasonConstants.DependentInvestmentIncome,
                "A dependent with investment income over the limit needs Form 8615.");
    }

    private static void ValidateHsa(ReturnInput input, TaxYearRules rules)
    {
        var accounts = input.HsaAccounts ?? [];
        if (accounts.GroupBy(a => a.Role).Any(g => g.Count() > 1))
            throw new ReturnInputException("Only one HSA per person is supported.");

        foreach (var account in accounts)
        {
            if (input.Filers.All(f => f.Role != account.Role))
                throw new ReturnInputException($"An HSA belongs to the {account.Role} filer, who is not on this return.");
            if (account.MonthlyCoverage.Count != 12)
                throw new ReturnInputException("An HSA needs coverage for each of the 12 months.");
            if (account.PersonalContributions < 0 || account.Distributions < 0 || account.QualifiedExpensesPaid < 0)
                throw new ReturnInputException("Amounts cannot be negative.");
            if (account.FamilyLimitShare is < 0m or > 1m)
                throw new ReturnInputException("The family limit share must be between 0 and 1.");
        }

        if (accounts.Count == 2 && Math.Abs(accounts[0].FamilyLimitShare + accounts[1].FamilyLimitShare - 1m) > 0.0001m)
            throw new ReturnInputException("The two spouses' shares of the family limit must add up to 100%.");

        // Box 12 code W means an HSA exists, so Form 8889 is required for that person.
        foreach (var role in input.W2s.Where(w => w.Box12Entries.Any(e => e.Code == Box12CodeConstants.W)).Select(w => w.FilerRole).Distinct())
        {
            if (accounts.All(a => a.Role != role))
                throw new ReturnInputException($"A W-2 for the {role} filer shows HSA contributions (box 12 code W); the HSA details are needed for Form 8889.");
        }
    }
}
