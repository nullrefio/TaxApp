using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>
/// Step 1. Wages and the other income documents (1099-INT, 1099-DIV, SSA-1099, 1099-R, 1099-G), total income,
/// adjustments (educator expenses, HSA deduction, early withdrawal penalty) and adjusted gross income.
/// </summary>
public sealed class IncomeStep : ICalculationStep
{
    public string Name => "Income";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var docs = input.IncomeDocuments ?? IncomeDocumentsInput.None;

        var wages = sheet.Set(LineIds.Wages, TaxFormConstants.Form1040, "Wages",
            input.W2s.Sum(w => w.Box1Wages),
            $"Sum of W-2 box 1 across {input.W2s.Count} W-2(s).");

        var interest = sheet.Set(LineIds.TaxableInterest, TaxFormConstants.Form1040, "Taxable interest",
            docs.Interest.Sum(i => i.TaxableInterest), $"Form 1099-INT boxes 1 and 3 across {docs.Interest.Count} form(s).");
        var taxExempt = sheet.Set(LineIds.TaxExemptInterest, TaxFormConstants.Form1040, "Tax-exempt interest",
            docs.Interest.Sum(i => i.TaxExemptInterest), "Form 1099-INT box 8. Not taxed, but it counts toward the taxable part of Social Security.");
        var qualified = sheet.Set(LineIds.QualifiedDividends, TaxFormConstants.Form1040, "Qualified dividends",
            docs.Dividends.Sum(d => d.QualifiedDividends), "Form 1099-DIV box 1b.");
        var ordinary = sheet.Set(LineIds.OrdinaryDividends, TaxFormConstants.Form1040, "Ordinary dividends",
            docs.Dividends.Sum(d => d.OrdinaryDividends), "Form 1099-DIV box 1a.");
        var distributions = sheet.Set(LineIds.CapitalGainDistributions, TaxFormConstants.Form1040, "Capital gain distributions",
            docs.Dividends.Sum(d => d.CapitalGainDistributions), "Form 1099-DIV box 2a. No Schedule D is needed when these are the only gains.");
        var schedD = ScheduleDWorksheet.Compute(sheet, input, rules, distributions);
        var capitalGains = sheet.Set(LineIds.CapitalGainOrLoss, TaxFormConstants.Form1040, "Capital gain or loss", schedD.CapitalGainOrLoss,
            schedD.Filed ? "From Schedule D: sales, capital gain distributions and any carryover; a net loss is limited each year."
                : "Capital gain distributions; no Schedule D is needed.");
        sheet.Set(LineIds.NetCapitalGain, TaxFormConstants.Form1040, "Net capital gain taxed at capital gain rates", schedD.NetCapitalGain,
            schedD.Filed ? "The smaller of Schedule D lines 15 and 16 when both are gains." : "Capital gain distributions.");

        var iraGross = sheet.Set(LineIds.IraGross, TaxFormConstants.Form1040, "IRA distributions",
            docs.Retirement.Where(r => r.IsIra).Sum(r => r.GrossDistribution), "Form 1099-R box 1 with the IRA box checked.");
        var iraTaxable = sheet.Set(LineIds.IraTaxable, TaxFormConstants.Form1040, "Taxable IRA distributions",
            docs.Retirement.Where(r => r.IsIra).Sum(TaxablePart), "Form 1099-R box 2a; rollovers and qualified Roth distributions are not taxable.");
        var pensionGross = sheet.Set(LineIds.PensionGross, TaxFormConstants.Form1040, "Pensions and annuities",
            docs.Retirement.Where(r => !r.IsIra).Sum(r => r.GrossDistribution), "Form 1099-R box 1.");
        var pensionTaxable = sheet.Set(LineIds.PensionTaxable, TaxFormConstants.Form1040, "Taxable pensions and annuities",
            docs.Retirement.Where(r => !r.IsIra).Sum(TaxablePart), "Form 1099-R box 2a; rollovers and qualified Roth distributions are not taxable.");

        sheet.Set(LineIds.EarlyDistributionTax, TaxFormConstants.Schedule2, "Additional tax on early distributions",
            docs.Retirement.Where(r => r.Code == RetirementDistributionCodeConstants.EarlyNoException).Sum(TaxablePart) * rules.InvestmentIncome.EarlyDistributionTaxRate,
            $"{rules.InvestmentIncome.EarlyDistributionTaxRate:P0} of taxable distributions with code 1 and no exception, entered directly on Schedule 2 without Form 5329.");

        var unemployment = sheet.Set(LineIds.Unemployment, TaxFormConstants.Schedule1, "Unemployment compensation",
            docs.Unemployment.Sum(u => u.Amount), "Form 1099-G box 1.");
        var hsaIncome = sheet.Get(LineIds.HsaTaxableDistributions);

        var educator = sheet.Set(LineIds.EducatorExpenses, TaxFormConstants.Schedule1, "Educator expenses",
            input.Filers.Where(f => f.IsEligibleEducator).Sum(f => Math.Min(f.EducatorExpenses, rules.EducatorExpenses.PerEducator)),
            $"Each eligible educator's expenses, up to {StepHelpers.Money(rules.EducatorExpenses.PerEducator)} per person.");
        var hsa = sheet.Get(LineIds.HsaDeduction);
        var penalty = sheet.Set(LineIds.EarlyWithdrawalPenalty, TaxFormConstants.Schedule1, "Penalty on early withdrawal of savings",
            docs.Interest.Sum(i => i.EarlyWithdrawalPenalty), "Form 1099-INT box 2.");
        var benefits = sheet.Set(LineIds.SocialSecurityBenefits, TaxFormConstants.Form1040, "Social Security benefits",
            docs.SocialSecurity.Sum(s => s.NetBenefits), "Form SSA-1099 box 5.");
        var otherIncome = wages + interest + ordinary + iraTaxable + pensionTaxable + capitalGains + unemployment + hsaIncome;
        var taxableBenefits = sheet.Set(LineIds.TaxableSocialSecurity, TaxFormConstants.Form1040, "Taxable Social Security benefits",
            SocialSecurityBenefitsWorksheet.Compute(sheet, input.FilingStatus, rules, benefits, otherIncome, taxExempt, educator + hsa + penalty),
            "From the Social Security Benefits Worksheet.");

        var magi = otherIncome + taxableBenefits - educator - hsa - penalty;
        var iraDeduction = RetirementDeductions.Ira(sheet, input, rules, magi, benefits);
        var studentLoan = RetirementDeductions.StudentLoan(sheet, input, rules, magi - iraDeduction);
        var adjustments = sheet.Set(LineIds.AdjustmentsToIncome, TaxFormConstants.Form1040, "Adjustments to income",
            educator + hsa + penalty + iraDeduction + studentLoan,
            $"Schedule 1 Part II: educator expenses {StepHelpers.Money(educator)}, HSA deduction {StepHelpers.Money(hsa)}, early withdrawal penalty {StepHelpers.Money(penalty)}, IRA deduction {StepHelpers.Money(iraDeduction)} and student loan interest {StepHelpers.Money(studentLoan)}.");

        sheet.Set(LineIds.TotalIncome, TaxFormConstants.Form1040, "Total income", otherIncome + taxableBenefits,
            $"Wages, interest, dividends, retirement income, capital gain distributions, unemployment, taxable HSA distributions ({StepHelpers.Money(hsaIncome)}) and taxable Social Security ({StepHelpers.Money(taxableBenefits)}).");

        var agi = sheet.Set(LineIds.AdjustedGrossIncome, TaxFormConstants.Form1040, "Adjusted gross income",
            Math.Max(0m, sheet.Get(LineIds.TotalIncome) - adjustments),
            $"Total income minus adjustments of {StepHelpers.Money(adjustments)}.");

        var investment = sheet.Set(LineIds.InvestmentIncome, TaxFormConstants.Form1040, "Investment income",
            interest + ordinary + Math.Max(0m, capitalGains), "Interest, ordinary dividends and net capital gain.");
        if (investment > 0m && agi > rules.InvestmentIncome.NetInvestmentIncomeTaxThreshold.ForRates(input.FilingStatus))
            throw new RuleNotSupportedException(GateReasonConstants.InvestmentIncomeTax,
                "Investment income with income over the threshold owes the Net Investment Income Tax (Form 8960).");
    }

    /// <summary>The taxable amount of a 1099-R: rollovers and qualified Roth distributions are never taxable.</summary>
    internal static decimal TaxablePart(RetirementDistributionInput r)
        => r.Code is RetirementDistributionCodeConstants.Rollover or RetirementDistributionCodeConstants.QualifiedRoth ? 0m : r.TaxableAmount;
}
