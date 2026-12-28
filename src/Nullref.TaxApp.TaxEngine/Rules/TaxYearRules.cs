namespace Nullref.TaxApp.TaxEngine.Rules;

/// <summary>
/// One tax year's rules, deserialized from <c>TaxYearNNNN.json</c>. This is the only place a dollar
/// amount, rate or threshold lives. Every section carries a <c>Source</c> naming the IRS document it
/// was transcribed from.
/// </summary>
public sealed class TaxYearRules
{
    public int TaxYear { get; set; }

    /// <summary>"draft" until every figure has been checked against the final IRS documents, then "final".</summary>
    public string Status { get; set; } = string.Empty;

    public ByFilingStatus<decimal> StandardDeduction { get; set; } = new();
    public AdditionalDeductionRules AdditionalStandardDeduction { get; set; } = new();
    public Dictionary<string, List<BracketRule>> Brackets { get; set; } = [];
    public TaxTableRules TaxTable { get; set; } = new();
    public ChildTaxCreditRules ChildTaxCredit { get; set; } = new();
    public CappedDeductionRules QualifiedTips { get; set; } = new();
    public CappedDeductionRules QualifiedOvertime { get; set; } = new();
    public SeniorDeductionRules SeniorDeduction { get; set; } = new();
    public CharitableRules Charitable { get; set; } = new();
    public PayrollTaxRules PayrollTax { get; set; } = new();
    public Box12Rules Box12 { get; set; } = new();
    public DependentStandardDeductionRules DependentStandardDeduction { get; set; } = new();
    public EducatorExpenseRules EducatorExpenses { get; set; } = new();
    public HsaRules Hsa { get; set; } = new();
    public SocialSecurityBenefitRules SocialSecurityBenefits { get; set; } = new();
    public CapitalGainRules CapitalGains { get; set; } = new();
    public InvestmentIncomeRules InvestmentIncome { get; set; } = new();
    public EarnedIncomeCreditRules Eitc { get; set; } = new();
    public SaversCreditRules SaversCredit { get; set; } = new();
    public StudentLoanInterestRules StudentLoanInterest { get; set; } = new();
    public IraRules Ira { get; set; } = new();
    public DependentCareRules DependentCare { get; set; } = new();
    public EducationCreditRules Education { get; set; } = new();
}

/// <summary>Form 2441: the credit rate falls from <see cref="MaxRate"/> to <see cref="FirstFloorRate"/>, then to <see cref="SecondFloorRate"/> at higher incomes.</summary>
public sealed class DependentCareRules
{
    public int QualifyingAge { get; set; }
    public int MinMonthsLived { get; set; }
    public decimal ExpenseLimitOnePerson { get; set; }
    public decimal ExpenseLimitTwoOrMore { get; set; }
    public decimal MaxRate { get; set; }
    public decimal FirstStepStart { get; set; }
    public decimal FirstStepWidth { get; set; }
    public decimal FirstFloorRate { get; set; }
    public ByFilingStatus<decimal> SecondStepStart { get; set; } = new();
    public ByFilingStatus<decimal> SecondStepWidth { get; set; } = new();
    public decimal SecondFloorRate { get; set; }
    public string Source { get; set; } = string.Empty;
}

/// <summary>Form 8863: American Opportunity Credit (AOTC) and Lifetime Learning Credit (LLC).</summary>
public sealed class EducationCreditRules
{
    public decimal AotcFirstTier { get; set; }
    public decimal AotcFirstRate { get; set; }
    public decimal AotcSecondTier { get; set; }
    public decimal AotcSecondRate { get; set; }
    public decimal AotcRefundableRate { get; set; }
    public decimal LlcMaxExpenses { get; set; }
    public decimal LlcRate { get; set; }
    public ByFilingStatus<decimal> PhaseOutStart { get; set; } = new();
    public ByFilingStatus<decimal> PhaseOutEnd { get; set; } = new();
    public int RefundableMinAge { get; set; }
    public string Source { get; set; } = string.Empty;
}

/// <summary>One row of the Earned Income Credit parameters: by number of qualifying children (0, 1, 2, 3 or more).</summary>
public sealed class EarnedIncomeCreditChildRule
{
    public int Children { get; set; }

    /// <summary>Earned income at which the credit stops growing.</summary>
    public decimal EarnedIncomeAmount { get; set; }
    public decimal CreditRate { get; set; }
    public decimal PhaseOutRate { get; set; }

    /// <summary>Income where the credit starts to shrink: by filing status (joint, or everyone else).</summary>
    public ByFilingStatus<decimal> PhaseOutStart { get; set; } = new();
}

public sealed class EarnedIncomeCreditRules
{
    public decimal InvestmentIncomeLimit { get; set; }

    /// <summary>With no qualifying children the filer (or one spouse) must be at least this old, and under <see cref="MaxAgeWithoutChildren"/>... counted as years at year end.</summary>
    public int MinAgeWithoutChildren { get; set; }
    public int MaxAgeWithoutChildren { get; set; }
    public int ChildAgeLimit { get; set; }
    public int StudentAgeLimit { get; set; }
    public int MinMonthsLived { get; set; }
    public int MaxChildrenCounted { get; set; }

    /// <summary>The published EIC Table has rows this wide; the credit for a row is computed at its midpoint.</summary>
    public decimal TableRowWidth { get; set; }
    public List<EarnedIncomeCreditChildRule> ByChildren { get; set; } = [];
    public string Source { get; set; } = string.Empty;
}

/// <summary>Form 8880: AGI ceilings for the 50%, 20% and 10% rates.</summary>
public sealed class SaversCreditRules
{
    public decimal ContributionLimit { get; set; }
    public int MinAge { get; set; }
    public ByFilingStatus<decimal> FiftyPercentMax { get; set; } = new();
    public ByFilingStatus<decimal> TwentyPercentMax { get; set; } = new();
    public ByFilingStatus<decimal> TenPercentMax { get; set; } = new();
    public string Source { get; set; } = string.Empty;
}

public sealed class StudentLoanInterestRules
{
    public decimal MaxDeduction { get; set; }
    public ByFilingStatus<decimal> PhaseOutStart { get; set; } = new();
    public ByFilingStatus<decimal> PhaseOutEnd { get; set; } = new();
    public string Source { get; set; } = string.Empty;
}

public sealed class IraRules
{
    public decimal ContributionLimit { get; set; }
    public decimal CatchUpAmount { get; set; }
    public int CatchUpAge { get; set; }

    /// <summary>Deduction phase-out when the contributor is covered by a workplace plan: single (also head of household), and joint (also surviving spouse).</summary>
    public ByFilingStatus<decimal> CoveredPhaseOutStart { get; set; } = new();
    public ByFilingStatus<decimal> CoveredPhaseOutEnd { get; set; } = new();

    /// <summary>Joint filers where only the spouse is covered.</summary>
    public decimal SpouseCoveredPhaseOutStart { get; set; }
    public decimal SpouseCoveredPhaseOutEnd { get; set; }

    /// <summary>Reduced limits are rounded up to this, and are at least <see cref="MinimumReducedLimit"/> while above zero.</summary>
    public decimal ReductionRounding { get; set; }
    public decimal MinimumReducedLimit { get; set; }

    public ByFilingStatus<decimal> RothPhaseOutStart { get; set; } = new();
    public string Source { get; set; } = string.Empty;
}

/// <summary>The Social Security Benefits Worksheet (Publication 915). The base amounts are fixed by law and not indexed.</summary>
public sealed class SocialSecurityBenefitRules
{
    public ByFilingStatus<decimal> BaseAmount { get; set; } = new();
    public ByFilingStatus<decimal> AdjustedBaseAmount { get; set; } = new();
    public decimal LowerTierRate { get; set; }
    public decimal UpperTierRate { get; set; }
    public string Source { get; set; } = string.Empty;
}

/// <summary>The Qualified Dividends and Capital Gain Tax Worksheet: the top of the 0% and 15% rates, by taxable income.</summary>
public sealed class CapitalGainRules
{
    public ByFilingStatus<decimal> ZeroRateMax { get; set; } = new();
    public ByFilingStatus<decimal> FifteenRateMax { get; set; } = new();
    public decimal FifteenRate { get; set; }
    public decimal TwentyRate { get; set; }

    /// <summary>The most a net capital loss can reduce income in one year ($3,000; half that when married filing separately).</summary>
    public decimal LossLimit { get; set; }
    public string Source { get; set; } = string.Empty;
}

/// <summary>Interest, dividend and retirement-distribution thresholds that decide which forms a return needs.</summary>
public sealed class InvestmentIncomeRules
{
    /// <summary>Schedule B is required when interest or ordinary dividends are over this.</summary>
    public decimal ScheduleBThreshold { get; set; }

    /// <summary>A dependent with investment income over this owes tax at the parents' rate (Form 8615).</summary>
    public decimal DependentInvestmentIncomeLimit { get; set; }

    /// <summary>Net Investment Income Tax applies above this income (Form 8960); fixed by law.</summary>
    public ByFilingStatus<decimal> NetInvestmentIncomeTaxThreshold { get; set; } = new();

    /// <summary>Additional tax on an early retirement distribution with no exception.</summary>
    public decimal EarlyDistributionTaxRate { get; set; }
    public string Source { get; set; } = string.Empty;
}

/// <summary>Health savings account limits and the additional tax on distributions not used for medical expenses.</summary>
public sealed class HsaRules
{
    public decimal SelfOnlyLimit { get; set; }
    public decimal FamilyLimit { get; set; }

    /// <summary>Extra contribution for an account holder at least <see cref="CatchUpAge"/> at the end of the year.</summary>
    public decimal CatchUpAmount { get; set; }
    public int CatchUpAge { get; set; }

    /// <summary>Rate on distributions not used for qualified medical expenses.</summary>
    public decimal AdditionalTaxRate { get; set; }

    /// <summary>The additional tax does not apply from this age (or when disabled).</summary>
    public int AdditionalTaxExemptAge { get; set; }
    public string Source { get; set; } = string.Empty;
}

/// <summary>Standard deduction for a filer someone else can claim: the larger of the minimum or earned income plus the add-on, up to the regular amount.</summary>
public sealed class DependentStandardDeductionRules
{
    public decimal Minimum { get; set; }
    public decimal EarnedIncomeAddOn { get; set; }
    public string Source { get; set; } = string.Empty;
}

public sealed class EducatorExpenseRules
{
    /// <summary>The most each eligible educator can deduct; both spouses can each take it on a joint return.</summary>
    public decimal PerEducator { get; set; }
    public string Source { get; set; } = string.Empty;
}

public sealed class ByFilingStatus<T>
{
    public T Single { get; set; } = default!;
    public T MarriedFilingJointly { get; set; } = default!;
    public T HeadOfHousehold { get; set; } = default!;
    public string Source { get; set; } = string.Empty;

    /// <summary>Like <see cref="For"/>, but a qualifying surviving spouse gets the joint value (rates, capital gain breakpoints, NIIT).</summary>
    public T ForRates(FilingStatusConstants status)
        => status == FilingStatusConstants.QualifyingSurvivingSpouse ? MarriedFilingJointly : For(status);

    public T For(FilingStatusConstants status) => status switch
    {
        FilingStatusConstants.Single => Single,
        FilingStatusConstants.MarriedFilingJointly => MarriedFilingJointly,
        FilingStatusConstants.HeadOfHousehold => HeadOfHousehold,
        // Qualifying surviving spouse uses the joint standard deduction and rates (read directly where that is true);
        // every other threshold, cap and phase-out in the law treats this status like an unmarried filer.
        FilingStatusConstants.QualifyingSurvivingSpouse => Single,
        _ => throw new ReturnInputException($"Filing status {status} is not supported.")
    };
}

public sealed class AdditionalDeductionRules
{
    public decimal PerConditionUnmarried { get; set; }
    public decimal PerConditionMarried { get; set; }

    /// <summary>The age at which the extra deduction starts; a filer born on January 1 of (year - age + 1) or earlier qualifies.</summary>
    public int SeniorAge { get; set; }
    public string Source { get; set; } = string.Empty;
}

/// <summary>Top of the bracket (inclusive) and its rate. The last bracket has no top.</summary>
public sealed class BracketRule
{
    public decimal? UpTo { get; set; }
    public decimal Rate { get; set; }
}

public sealed class TaxTableRules
{
    /// <summary>Taxable income at or above this uses the rate schedule instead of the table.</summary>
    public decimal MaxIncome { get; set; }

    /// <summary>Row width from <see cref="FineRowUpTo"/> to <see cref="MaxIncome"/>.</summary>
    public decimal RowWidth { get; set; }

    /// <summary>Row width from <see cref="SpecialRowsEnd"/> to <see cref="FineRowUpTo"/>.</summary>
    public decimal FineRowWidth { get; set; }

    public decimal FineRowUpTo { get; set; }

    /// <summary>The irregular rows under <see cref="SpecialRowsEnd"/>, as ascending upper edges (for example 5, 15, 25).</summary>
    public List<decimal> SpecialRowEdges { get; set; } = [];

    public decimal SpecialRowsEnd => SpecialRowEdges.Count == 0 ? 0 : SpecialRowEdges[^1];
    public string Source { get; set; } = string.Empty;
}

public sealed class ChildTaxCreditRules
{
    public decimal CreditPerChild { get; set; }
    public decimal CreditPerOtherDependent { get; set; }
    public decimal RefundablePerChild { get; set; }
    public decimal EarnedIncomeFloor { get; set; }
    public decimal EarnedIncomeRate { get; set; }
    public int ThreeChildMinimum { get; set; }
    public int ChildMaxAge { get; set; }
    public int MinMonthsLivedForChild { get; set; }
    public ByFilingStatus<decimal> PhaseOutThreshold { get; set; } = new();
    public decimal PhaseOutStepAmount { get; set; }
    public decimal PhaseOutReductionPerStep { get; set; }
    public string Source { get; set; } = string.Empty;
}

public sealed class CappedDeductionRules
{
    public ByFilingStatus<decimal> Cap { get; set; } = new();
    public ByFilingStatus<decimal> PhaseOutThreshold { get; set; } = new();
    public decimal PhaseOutStepAmount { get; set; }
    public decimal PhaseOutReductionPerStep { get; set; }
    /// <summary>Whether the W-2 must carry the box 14b occupation code. 2025 W-2 forms have no such box (the 2026 W-2 adds it).</summary>
    public bool RequiresOccupationCode { get; set; } = true;
    public string Source { get; set; } = string.Empty;
}

public sealed class SeniorDeductionRules
{
    public decimal PerFiler { get; set; }
    public ByFilingStatus<decimal> PhaseOutThreshold { get; set; } = new();
    public decimal PhaseOutRate { get; set; }
    public string Source { get; set; } = string.Empty;
}

public sealed class CharitableRules
{
    public ByFilingStatus<decimal> Cap { get; set; } = new();
    public string Source { get; set; } = string.Empty;
}

/// <summary>Social Security and Medicare payroll tax figures: excess Social Security (Schedule 3) and Additional Medicare Tax (Form 8959).</summary>
public sealed class PayrollTaxRules
{
    public decimal SocialSecurityWageBase { get; set; }
    public decimal SocialSecurityRate { get; set; }
    public decimal MedicareRate { get; set; }
    public decimal AdditionalMedicareRate { get; set; }

    /// <summary>Medicare wages above this (by filing status) owe the Additional Medicare Tax; fixed by law, not indexed.</summary>
    public ByFilingStatus<decimal> AdditionalMedicareThreshold { get; set; } = new();
    public string Source { get; set; } = string.Empty;

    /// <summary>The most Social Security tax one person can owe in the year, to the cent.</summary>
    public decimal SocialSecurityMaxTax => Math.Round(SocialSecurityWageBase * SocialSecurityRate, 2, MidpointRounding.AwayFromZero);
}

/// <summary>W-2 box 12 codes a return may carry. Any other code stops the return.</summary>
public sealed class Box12Rules
{
    public List<string> AllowedCodes { get; set; } = [];
    public string Source { get; set; } = string.Empty;

    public bool IsAllowed(Box12CodeConstants code) => AllowedCodes.Contains(code.ToString(), StringComparer.Ordinal);
}
