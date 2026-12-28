using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>
/// Form 8889, one per person with an HSA: the contribution limit from the monthly coverage, the deduction for
/// contributions made outside payroll (payroll contributions are W-2 box 12 code W, already left out of box 1),
/// and the taxable part of distributions with its 20% additional tax. Runs first because the deduction and the
/// taxable distributions feed the income step.
/// </summary>
public sealed class HsaStep : ICalculationStep
{
    public string Name => "Health savings accounts";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var hsa = rules.Hsa;
        var accounts = input.HsaAccounts ?? [];
        var shared = input.FilingStatus == FilingStatusConstants.MarriedFilingJointly && accounts.Count == 2;

        decimal deduction = 0, taxable = 0, additionalTax = 0;

        foreach (var account in accounts.OrderBy(a => a.Role))
        {
            var filer = input.Filers.First(f => f.Role == account.Role);
            var other = shared ? accounts.First(a => a.Role != account.Role) : null;
            var role = account.Role;

            var limit = MonthlyLimits(account, other, hsa, out var eligibleMonths);
            var catchUp = IsAtLeast(filer, hsa.CatchUpAge, input.TaxYear) ? hsa.CatchUpAmount * eligibleMonths / 12m : 0m;

            sheet.Set(LineIds.Hsa(role, "BaseLimit"), TaxFormConstants.Form8889, "Contribution limit before the catch-up (lines 3 and 6)", limit,
                "Monthly limits for the covered months, averaged over the year.");
            sheet.Set(LineIds.Hsa(role, "CatchUp"), TaxFormConstants.Form8889, "Additional contribution amount (line 7)", catchUp,
                "The catch-up amount for age " + hsa.CatchUpAge + " or older, for the covered months.");

            var total = sheet.Set(LineIds.Hsa(role, "Limit"), TaxFormConstants.Form8889, "Contribution limit (line 8)",
                limit + catchUp,
                $"Monthly limits for {eligibleMonths} covered month(s) averaged over the year" +
                (catchUp > 0 ? $", plus {StepHelpers.Money(catchUp)} for age {hsa.CatchUpAge} or older" : "") + ".");

            var employer = sheet.Set(LineIds.Hsa(role, "Employer"), TaxFormConstants.Form8889, "Employer and payroll contributions (line 9)",
                input.W2s.Where(w => w.FilerRole == role).SelectMany(w => w.Box12Entries)
                    .Where(e => e.Code == Box12CodeConstants.W).Sum(e => e.Amount),
                "W-2 box 12 code W. Already left out of box 1, so it is not deducted again.");

            var personal = sheet.Set(LineIds.Hsa(role, "Personal"), TaxFormConstants.Form8889, "Contributions you made (line 2)",
                account.PersonalContributions, "Contributions made outside payroll.");

            if (employer + personal > total)
                throw new RuleNotSupportedException(GateReasonConstants.HsaContributionOverLimit,
                    $"HSA contributions of {StepHelpers.Money(employer + personal)} are over the limit of {StepHelpers.Money(total)}.");

            var personalDeduction = sheet.Set(LineIds.Hsa(role, "Deduction"), TaxFormConstants.Form8889, "HSA deduction (line 13)",
                Math.Min(personal, Math.Max(0m, total - employer)),
                "Contributions you made, limited to the contribution limit less employer and payroll contributions.");
            deduction += personalDeduction;

            var distributions = sheet.Set(LineIds.Hsa(role, "Distributions"), TaxFormConstants.Form8889, "Total distributions (line 14c)",
                account.Distributions, "Form 1099-SA box 1.");
            var expenses = sheet.Set(LineIds.Hsa(role, "Expenses"), TaxFormConstants.Form8889, "Qualified medical expenses (line 15)",
                account.QualifiedExpensesPaid, "Paid from the HSA distributions.");
            var personTaxable = sheet.Set(LineIds.Hsa(role, "Taxable"), TaxFormConstants.Form8889, "Taxable distributions (line 16)",
                Math.Max(0m, distributions - expenses),
                $"Distributions {StepHelpers.Money(distributions)} minus qualified expenses {StepHelpers.Money(expenses)}, if positive.");
            taxable += personTaxable;

            var exempt = account.IsDisabled || IsAtLeast(filer, hsa.AdditionalTaxExemptAge, input.TaxYear);
            additionalTax += sheet.Set(LineIds.Hsa(role, "AdditionalTax"), TaxFormConstants.Form8889, "Additional tax (line 17b)",
                exempt ? 0m : personTaxable * hsa.AdditionalTaxRate,
                exempt
                    ? $"No additional tax: age {hsa.AdditionalTaxExemptAge} or older, or disabled."
                    : $"{hsa.AdditionalTaxRate:P0} of the taxable distributions.");
        }

        sheet.Set(LineIds.HsaDeduction, TaxFormConstants.Schedule1, "HSA deduction", deduction, "Form 8889 line 13, to Schedule 1.");
        sheet.Set(LineIds.HsaTaxableDistributions, TaxFormConstants.Schedule1, "Taxable HSA distributions", taxable, "Form 8889 line 16, to Schedule 1.");
        sheet.Set(LineIds.HsaAdditionalTax, TaxFormConstants.Schedule2, "Additional tax on HSA distributions", additionalTax, "Form 8889 line 17b, to Schedule 2.");
    }

    /// <summary>
    /// Sum of the monthly limits for a person. When both spouses have an HSA and either has family coverage that month,
    /// both count as covered by family and split the family limit by <see cref="HsaInput.FamilyLimitShare"/>.
    /// </summary>
    private static decimal MonthlyLimits(HsaInput account, HsaInput? other, HsaRules hsa, out int eligibleMonths)
    {
        decimal total = 0;
        eligibleMonths = 0;
        for (var m = 0; m < 12; m++)
        {
            var own = account.MonthlyCoverage[m];
            if (own == HsaCoverageConstants.None) continue;

            eligibleMonths++;
            var family = own == HsaCoverageConstants.Family || other?.MonthlyCoverage[m] == HsaCoverageConstants.Family;
            total += family
                ? hsa.FamilyLimit / 12m * (other is null ? 1m : account.FamilyLimitShare)
                : hsa.SelfOnlyLimit / 12m;
        }

        return total;
    }

    /// <summary>The IRS counts someone born on January 1 as a year older at the end of the previous year.</summary>
    private static bool IsAtLeast(FilerInput filer, int age, int taxYear)
        => filer.DateOfBirth <= new DateOnly(taxYear - age + 1, 1, 1);
}
