namespace Nullref.TaxApp.TaxEngine.Rules;

/// <summary>Checks a rules file is complete and self-consistent before the engine will use it.</summary>
public static class TaxYearRulesValidator
{
    public static void ThrowIfInvalid(TaxYearRules rules)
    {
        var problems = Validate(rules);
        if (problems.Count > 0)
            throw new InvalidOperationException(
                $"Tax year {rules.TaxYear} rules are invalid:{Environment.NewLine}" + string.Join(Environment.NewLine, problems));
    }

    public static List<string> Validate(TaxYearRules rules)
    {
        var problems = new List<string>();

        if (rules.TaxYear < 2000) problems.Add("taxYear is missing.");
        if (rules.Status is not ("draft" or "final")) problems.Add("status must be \"draft\" or \"final\".");

        CheckByStatus(problems, "standardDeduction", rules.StandardDeduction);
        Require(problems, "additionalStandardDeduction.source", rules.AdditionalStandardDeduction.Source);
        Positive(problems, "additionalStandardDeduction.perConditionUnmarried", rules.AdditionalStandardDeduction.PerConditionUnmarried);
        Positive(problems, "additionalStandardDeduction.perConditionMarried", rules.AdditionalStandardDeduction.PerConditionMarried);
        Positive(problems, "additionalStandardDeduction.seniorAge", rules.AdditionalStandardDeduction.SeniorAge);

        foreach (var status in new[] { FilingStatusConstants.Single, FilingStatusConstants.MarriedFilingJointly, FilingStatusConstants.HeadOfHousehold })
        {
            if (!rules.Brackets.TryGetValue(status.ToString(), out var brackets) || brackets.Count == 0)
            {
                problems.Add($"brackets.{status} is missing.");
                continue;
            }

            decimal previous = 0;
            for (var i = 0; i < brackets.Count; i++)
            {
                var bracket = brackets[i];
                var isLast = i == brackets.Count - 1;
                if (bracket.Rate <= 0 || bracket.Rate >= 1) problems.Add($"brackets.{status}[{i}].rate must be between 0 and 1.");
                if (isLast)
                {
                    if (bracket.UpTo is not null) problems.Add($"brackets.{status}: the last bracket must have no upTo.");
                }
                else if (bracket.UpTo is null || bracket.UpTo <= previous)
                {
                    problems.Add($"brackets.{status}[{i}].upTo must ascend.");
                }
                else
                {
                    previous = bracket.UpTo.Value;
                }
            }
        }

        var table = rules.TaxTable;
        Require(problems, "taxTable.source", table.Source);
        Positive(problems, "taxTable.maxIncome", table.MaxIncome);
        Positive(problems, "taxTable.rowWidth", table.RowWidth);
        Positive(problems, "taxTable.fineRowWidth", table.FineRowWidth);
        if (table.SpecialRowEdges.Count == 0) problems.Add("taxTable.specialRowEdges is missing.");
        if (table.SpecialRowEdges.Zip(table.SpecialRowEdges.Skip(1), (a, b) => b <= a).Any(x => x)) problems.Add("taxTable.specialRowEdges must ascend.");
        if (table.FineRowUpTo <= table.SpecialRowsEnd) problems.Add("taxTable.fineRowUpTo must exceed the special rows.");
        if (table.MaxIncome <= table.FineRowUpTo) problems.Add("taxTable.maxIncome must exceed fineRowUpTo.");
        if (table.RowWidth > 0 && (table.MaxIncome - table.FineRowUpTo) % table.RowWidth != 0) problems.Add("taxTable rows must divide evenly up to maxIncome.");
        if (table.FineRowWidth > 0 && (table.FineRowUpTo - table.SpecialRowsEnd) % table.FineRowWidth != 0) problems.Add("taxTable fine rows must divide evenly up to fineRowUpTo.");

        var ctc = rules.ChildTaxCredit;
        Require(problems, "childTaxCredit.source", ctc.Source);
        Positive(problems, "childTaxCredit.creditPerChild", ctc.CreditPerChild);
        Positive(problems, "childTaxCredit.creditPerOtherDependent", ctc.CreditPerOtherDependent);
        Positive(problems, "childTaxCredit.refundablePerChild", ctc.RefundablePerChild);
        Positive(problems, "childTaxCredit.earnedIncomeRate", ctc.EarnedIncomeRate);
        Positive(problems, "childTaxCredit.threeChildMinimum", ctc.ThreeChildMinimum);
        Positive(problems, "childTaxCredit.childMaxAge", ctc.ChildMaxAge);
        Positive(problems, "childTaxCredit.minMonthsLivedForChild", ctc.MinMonthsLivedForChild);
        Positive(problems, "childTaxCredit.phaseOutStepAmount", ctc.PhaseOutStepAmount);
        Positive(problems, "childTaxCredit.phaseOutReductionPerStep", ctc.PhaseOutReductionPerStep);
        CheckByStatus(problems, "childTaxCredit.phaseOutThreshold", ctc.PhaseOutThreshold);

        CheckCapped(problems, "qualifiedTips", rules.QualifiedTips);
        CheckCapped(problems, "qualifiedOvertime", rules.QualifiedOvertime);

        var senior = rules.SeniorDeduction;
        Require(problems, "seniorDeduction.source", senior.Source);
        Positive(problems, "seniorDeduction.perFiler", senior.PerFiler);
        Positive(problems, "seniorDeduction.phaseOutRate", senior.PhaseOutRate);
        CheckByStatus(problems, "seniorDeduction.phaseOutThreshold", senior.PhaseOutThreshold);

        Require(problems, "charitable.source", rules.Charitable.Source);
        // A cap of zero means the deduction does not exist that year (it starts with tax year 2026).
        Require(problems, "charitable.cap.source", rules.Charitable.Cap.Source);
        if (rules.Charitable.Cap.Single < 0 || rules.Charitable.Cap.MarriedFilingJointly < 0 || rules.Charitable.Cap.HeadOfHousehold < 0)
            problems.Add("charitable.cap cannot be negative.");

        var payroll = rules.PayrollTax;
        Require(problems, "payrollTax.source", payroll.Source);
        Positive(problems, "payrollTax.socialSecurityWageBase", payroll.SocialSecurityWageBase);
        Positive(problems, "payrollTax.socialSecurityRate", payroll.SocialSecurityRate);
        Positive(problems, "payrollTax.medicareRate", payroll.MedicareRate);
        Positive(problems, "payrollTax.additionalMedicareRate", payroll.AdditionalMedicareRate);
        CheckByStatus(problems, "payrollTax.additionalMedicareThreshold", payroll.AdditionalMedicareThreshold);

        Require(problems, "dependentStandardDeduction.source", rules.DependentStandardDeduction.Source);
        Positive(problems, "dependentStandardDeduction.minimum", rules.DependentStandardDeduction.Minimum);
        Positive(problems, "dependentStandardDeduction.earnedIncomeAddOn", rules.DependentStandardDeduction.EarnedIncomeAddOn);
        Require(problems, "educatorExpenses.source", rules.EducatorExpenses.Source);
        Positive(problems, "educatorExpenses.perEducator", rules.EducatorExpenses.PerEducator);

        var hsa = rules.Hsa;
        Require(problems, "hsa.source", hsa.Source);
        Positive(problems, "hsa.selfOnlyLimit", hsa.SelfOnlyLimit);
        Positive(problems, "hsa.familyLimit", hsa.FamilyLimit);
        Positive(problems, "hsa.catchUpAmount", hsa.CatchUpAmount);
        Positive(problems, "hsa.catchUpAge", hsa.CatchUpAge);
        Positive(problems, "hsa.additionalTaxRate", hsa.AdditionalTaxRate);
        Positive(problems, "hsa.additionalTaxExemptAge", hsa.AdditionalTaxExemptAge);

        var ssb = rules.SocialSecurityBenefits;
        Require(problems, "socialSecurityBenefits.source", ssb.Source);
        CheckByStatus(problems, "socialSecurityBenefits.baseAmount", ssb.BaseAmount);
        CheckByStatus(problems, "socialSecurityBenefits.adjustedBaseAmount", ssb.AdjustedBaseAmount);
        Positive(problems, "socialSecurityBenefits.lowerTierRate", ssb.LowerTierRate);
        Positive(problems, "socialSecurityBenefits.upperTierRate", ssb.UpperTierRate);

        var gains = rules.CapitalGains;
        Require(problems, "capitalGains.source", gains.Source);
        CheckByStatus(problems, "capitalGains.zeroRateMax", gains.ZeroRateMax);
        CheckByStatus(problems, "capitalGains.fifteenRateMax", gains.FifteenRateMax);
        Positive(problems, "capitalGains.fifteenRate", gains.FifteenRate);
        Positive(problems, "capitalGains.twentyRate", gains.TwentyRate);
        Positive(problems, "capitalGains.lossLimit", gains.LossLimit);

        var investment = rules.InvestmentIncome;
        Require(problems, "investmentIncome.source", investment.Source);
        Positive(problems, "investmentIncome.scheduleBThreshold", investment.ScheduleBThreshold);
        Positive(problems, "investmentIncome.dependentInvestmentIncomeLimit", investment.DependentInvestmentIncomeLimit);
        Positive(problems, "investmentIncome.earlyDistributionTaxRate", investment.EarlyDistributionTaxRate);
        CheckByStatus(problems, "investmentIncome.netInvestmentIncomeTaxThreshold", investment.NetInvestmentIncomeTaxThreshold);

        var eitc = rules.Eitc;
        Require(problems, "eitc.source", eitc.Source);
        Positive(problems, "eitc.investmentIncomeLimit", eitc.InvestmentIncomeLimit);
        Positive(problems, "eitc.minAgeWithoutChildren", eitc.MinAgeWithoutChildren);
        Positive(problems, "eitc.maxAgeWithoutChildren", eitc.MaxAgeWithoutChildren);
        Positive(problems, "eitc.tableRowWidth", eitc.TableRowWidth);
        if (eitc.ByChildren.Select(c => c.Children).Order().SequenceEqual([0, 1, 2, 3]) == false)
            problems.Add("eitc.byChildren must have exactly the rows 0, 1, 2 and 3.");
        foreach (var row in eitc.ByChildren)
        {
            Positive(problems, $"eitc.byChildren[{row.Children}].earnedIncomeAmount", row.EarnedIncomeAmount);
            Positive(problems, $"eitc.byChildren[{row.Children}].creditRate", row.CreditRate);
            Positive(problems, $"eitc.byChildren[{row.Children}].phaseOutRate", row.PhaseOutRate);
            CheckByStatus(problems, $"eitc.byChildren[{row.Children}].phaseOutStart", row.PhaseOutStart);
        }

        var savers = rules.SaversCredit;
        Require(problems, "saversCredit.source", savers.Source);
        Positive(problems, "saversCredit.contributionLimit", savers.ContributionLimit);
        Positive(problems, "saversCredit.minAge", savers.MinAge);
        CheckByStatus(problems, "saversCredit.fiftyPercentMax", savers.FiftyPercentMax);
        CheckByStatus(problems, "saversCredit.twentyPercentMax", savers.TwentyPercentMax);
        CheckByStatus(problems, "saversCredit.tenPercentMax", savers.TenPercentMax);

        var loans = rules.StudentLoanInterest;
        Require(problems, "studentLoanInterest.source", loans.Source);
        Positive(problems, "studentLoanInterest.maxDeduction", loans.MaxDeduction);
        CheckByStatus(problems, "studentLoanInterest.phaseOutStart", loans.PhaseOutStart);
        CheckByStatus(problems, "studentLoanInterest.phaseOutEnd", loans.PhaseOutEnd);

        var ira = rules.Ira;
        Require(problems, "ira.source", ira.Source);
        Positive(problems, "ira.contributionLimit", ira.ContributionLimit);
        Positive(problems, "ira.catchUpAmount", ira.CatchUpAmount);
        Positive(problems, "ira.catchUpAge", ira.CatchUpAge);
        Positive(problems, "ira.spouseCoveredPhaseOutStart", ira.SpouseCoveredPhaseOutStart);
        Positive(problems, "ira.spouseCoveredPhaseOutEnd", ira.SpouseCoveredPhaseOutEnd);
        Positive(problems, "ira.reductionRounding", ira.ReductionRounding);
        Positive(problems, "ira.minimumReducedLimit", ira.MinimumReducedLimit);
        CheckByStatus(problems, "ira.coveredPhaseOutStart", ira.CoveredPhaseOutStart);
        CheckByStatus(problems, "ira.coveredPhaseOutEnd", ira.CoveredPhaseOutEnd);
        CheckByStatus(problems, "ira.rothPhaseOutStart", ira.RothPhaseOutStart);

        var care = rules.DependentCare;
        Require(problems, "dependentCare.source", care.Source);
        Positive(problems, "dependentCare.qualifyingAge", care.QualifyingAge);
        Positive(problems, "dependentCare.minMonthsLived", care.MinMonthsLived);
        Positive(problems, "dependentCare.expenseLimitOnePerson", care.ExpenseLimitOnePerson);
        Positive(problems, "dependentCare.expenseLimitTwoOrMore", care.ExpenseLimitTwoOrMore);
        Positive(problems, "dependentCare.maxRate", care.MaxRate);
        Positive(problems, "dependentCare.firstStepWidth", care.FirstStepWidth);
        Positive(problems, "dependentCare.firstFloorRate", care.FirstFloorRate);
        Positive(problems, "dependentCare.secondFloorRate", care.SecondFloorRate);
        CheckByStatus(problems, "dependentCare.secondStepStart", care.SecondStepStart);
        CheckByStatus(problems, "dependentCare.secondStepWidth", care.SecondStepWidth);

        var education = rules.Education;
        Require(problems, "education.source", education.Source);
        Positive(problems, "education.aotcFirstTier", education.AotcFirstTier);
        Positive(problems, "education.aotcFirstRate", education.AotcFirstRate);
        Positive(problems, "education.aotcSecondTier", education.AotcSecondTier);
        Positive(problems, "education.aotcSecondRate", education.AotcSecondRate);
        Positive(problems, "education.aotcRefundableRate", education.AotcRefundableRate);
        Positive(problems, "education.llcMaxExpenses", education.LlcMaxExpenses);
        Positive(problems, "education.llcRate", education.LlcRate);
        Positive(problems, "education.refundableMinAge", education.RefundableMinAge);
        CheckByStatus(problems, "education.phaseOutStart", education.PhaseOutStart);
        CheckByStatus(problems, "education.phaseOutEnd", education.PhaseOutEnd);

        Require(problems, "box12.source", rules.Box12.Source);
        if (rules.Box12.AllowedCodes.Count == 0) problems.Add("box12.allowedCodes is missing.");
        foreach (var code in rules.Box12.AllowedCodes)
        {
            if (!Enum.TryParse<Box12CodeConstants>(code, ignoreCase: false, out var parsed) || parsed == Box12CodeConstants.Unknown)
                problems.Add($"box12.allowedCodes: \"{code}\" is not a known box 12 code.");
        }
        if (rules.Box12.AllowedCodes.Distinct(StringComparer.Ordinal).Count() != rules.Box12.AllowedCodes.Count)
            problems.Add("box12.allowedCodes has duplicates.");

        return problems;
    }

    private static void CheckCapped(List<string> problems, string name, CappedDeductionRules rules)
    {
        Require(problems, $"{name}.source", rules.Source);
        Positive(problems, $"{name}.phaseOutStepAmount", rules.PhaseOutStepAmount);
        Positive(problems, $"{name}.phaseOutReductionPerStep", rules.PhaseOutReductionPerStep);
        CheckByStatus(problems, $"{name}.cap", rules.Cap);
        CheckByStatus(problems, $"{name}.phaseOutThreshold", rules.PhaseOutThreshold);
    }

    private static void CheckByStatus(List<string> problems, string name, ByFilingStatus<decimal> values)
    {
        Require(problems, $"{name}.source", values.Source);
        Positive(problems, $"{name}.single", values.Single);
        Positive(problems, $"{name}.marriedFilingJointly", values.MarriedFilingJointly);
        Positive(problems, $"{name}.headOfHousehold", values.HeadOfHousehold);
    }

    private static void Require(List<string> problems, string name, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) problems.Add($"{name} is required (every figure cites its IRS source).");
    }

    private static void Positive(List<string> problems, string name, decimal value)
    {
        if (value <= 0) problems.Add($"{name} must be greater than zero.");
    }
}
