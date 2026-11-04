namespace Nullref.TaxApp.TaxEngine.Worksheet;

/// <summary>One computed line: its stable id, the form it prints on, a label, the whole-dollar amount and how it was reached.</summary>
public sealed record WorksheetLine(string LineId, TaxFormConstants Form, string Label, decimal Amount, string Explanation);

/// <summary>
/// The lines the engine has written so far. A step can only read a line an earlier step wrote:
/// <see cref="Get"/> throws for a line that does not exist yet, which is how a mis-ordered step shows up.
/// </summary>
public sealed class ReturnWorksheet
{
    private readonly List<WorksheetLine> _lines = [];
    private readonly Dictionary<string, WorksheetLine> _byId = new(StringComparer.Ordinal);

    public IReadOnlyList<WorksheetLine> Lines => _lines;

    /// <summary>Writes a line, rounded to whole dollars the way the IRS instructions round (halves away from zero).</summary>
    public decimal Set(string lineId, TaxFormConstants form, string label, decimal amount, string explanation)
    {
        if (_byId.ContainsKey(lineId))
            throw new InvalidOperationException($"Line {lineId} was written twice.");

        var rounded = Round(amount);
        var line = new WorksheetLine(lineId, form, label, rounded, explanation);
        _lines.Add(line);
        _byId[lineId] = line;
        return rounded;
    }

    public decimal Get(string lineId)
        => _byId.TryGetValue(lineId, out var line)
            ? line.Amount
            : throw new InvalidOperationException($"Line {lineId} has not been written yet; a step is reading a later step's line.");

    public bool Has(string lineId) => _byId.ContainsKey(lineId);

    public static decimal Round(decimal amount) => Math.Round(amount, 0, MidpointRounding.AwayFromZero);
}

/// <summary>The stable line ids the steps write. Printed line numbers come from the year's field map, not from here.</summary>
public static class LineIds
{
    public const string Wages = "F1040.Wages";
    public const string TotalIncome = "F1040.TotalIncome";
    public const string AdjustedGrossIncome = "F1040.AdjustedGrossIncome";
    public const string AdjustmentsToIncome = "F1040.AdjustmentsToIncome";
    public const string EstimatedPayments = "F1040.EstimatedPayments";
    public const string EducatorExpenses = "S1.EducatorExpenses";
    public const string StandardDeduction = "F1040.StandardDeduction";
    public const string Schedule1ADeduction = "F1040.Schedule1ADeduction";
    public const string CharitableDeduction = "F1040.CharitableDeduction";
    public const string TotalDeductions = "F1040.TotalDeductions";
    public const string TaxableIncome = "F1040.TaxableIncome";
    public const string Tax = "F1040.Tax";
    public const string NonrefundableCredits = "F1040.NonrefundableCredits";
    public const string TotalTax = "F1040.TotalTax";
    public const string Withholding = "F1040.Withholding";
    public const string AdditionalChildTaxCredit = "F1040.AdditionalChildTaxCredit";
    public const string AdditionalMedicareWithholding = "F1040.AdditionalMedicareWithholding";
    public const string ExcessSocialSecurityCredit = "F1040.ExcessSocialSecurityCredit";
    public const string TotalPayments = "F1040.TotalPayments";
    public const string Refund = "F1040.Refund";
    public const string AmountOwed = "F1040.AmountOwed";

    public const string TipsDeduction = "S1A.TipsDeduction";
    public const string OvertimeDeduction = "S1A.OvertimeDeduction";
    public const string SeniorDeduction = "S1A.SeniorDeduction";
    public const string Schedule1ATotal = "S1A.Total";

    public const string QualifyingChildren = "S8812.QualifyingChildren";
    public const string OtherDependents = "S8812.OtherDependents";
    public const string CreditBeforePhaseOut = "S8812.CreditBeforePhaseOut";
    public const string CreditAfterPhaseOut = "S8812.CreditAfterPhaseOut";
    public const string NonrefundableCredit = "S8812.NonrefundableCredit";
    public const string AdditionalChildTaxCreditLimit = "S8812.AdditionalChildTaxCreditLimit";
    public const string AdditionalChildTaxCreditAmount = "S8812.AdditionalChildTaxCredit";

    public const string MedicareWages = "F8959.MedicareWages";
    public const string MedicareThreshold = "F8959.Threshold";
    public const string MedicareWagesOverThreshold = "F8959.WagesOverThreshold";
    public const string AdditionalMedicareTax = "F8959.AdditionalMedicareTax";
    public const string MedicareTaxWithheld = "F8959.MedicareTaxWithheld";
    public const string RegularMedicareTax = "F8959.RegularMedicareTax";
    public const string AdditionalMedicareTaxWithheld = "F8959.AdditionalMedicareTaxWithheld";

    public const string ExcessSocialSecurity = "S3.ExcessSocialSecurity";

    public const string TaxExemptInterest = "F1040.TaxExemptInterest";
    public const string TaxableInterest = "F1040.TaxableInterest";
    public const string QualifiedDividends = "F1040.QualifiedDividends";
    public const string OrdinaryDividends = "F1040.OrdinaryDividends";
    public const string IraGross = "F1040.IraDistributions";
    public const string IraTaxable = "F1040.IraTaxable";
    public const string PensionGross = "F1040.PensionsAndAnnuities";
    public const string PensionTaxable = "F1040.PensionsTaxable";
    public const string SocialSecurityBenefits = "F1040.SocialSecurityBenefits";
    public const string TaxableSocialSecurity = "F1040.TaxableSocialSecurity";
    public const string CapitalGainDistributions = "F1040.CapitalGainDistributions";
    public const string CapitalGainOrLoss = "F1040.CapitalGainOrLoss";
    public const string NetCapitalGain = "F1040.NetCapitalGain";
    public const string CapitalLossCarryoverShort = "SD.CarryoverShort";
    public const string CapitalLossCarryoverLong = "SD.CarryoverLong";
    public const string Unemployment = "S1.Unemployment";
    public const string EarlyWithdrawalPenalty = "S1.EarlyWithdrawalPenalty";
    public const string EarlyDistributionTax = "S2.EarlyDistributionTax";
    public const string InvestmentIncome = "F1040.InvestmentIncome";
    public const string StudentLoanInterestDeduction = "S1.StudentLoanInterest";
    public const string IraDeduction = "S1.IraDeduction";
    public const string SaversCreditContributions = "F8880.Contributions";
    public const string SaversCreditRate = "F8880.RatePercent";
    public const string SaversCreditBeforeLimit = "F8880.CreditBeforeLimit";
    public const string SaversCredit = "S3.SaversCredit";
    public const string EicQualifyingChildren = "EIC.QualifyingChildren";
    public const string EicEarnedIncome = "EIC.EarnedIncome";
    public const string EarnedIncomeCredit = "F1040.EarnedIncomeCredit";
    public const string DependentCareExpenses = "F2441.Expenses";
    public const string DependentCareRate = "F2441.RatePercent";
    public const string DependentCareCredit = "S3.DependentCareCredit";
    public const string EducationAotc = "F8863.Aotc";
    public const string EducationLlc = "F8863.Llc";
    public const string EducationNonrefundable = "S3.EducationCredit";
    public const string EducationRefundableAotc = "F8863.RefundableAotc";
    public const string EducationRefundableAotcPayment = "F1040.RefundableAotc";
    public const string EarnedIncomeCreditPayment = "F1040.EarnedIncomeCreditPayment";

    /// <summary>An IRA deduction line for one person, for example <c>S1.IraDeduction.Primary</c>.</summary>
    public static string Ira(FilerRoleConstants role) => $"S1.IraDeduction.{role}"; 

    /// <summary>A line of the Social Security Benefits Worksheet, for example <c>WS.SSB.L18</c>.</summary>
    public static string SocialSecurityWorksheet(int line) => $"WS.SSB.L{line}";

    /// <summary>A line of the Qualified Dividends and Capital Gain Tax Worksheet, for example <c>WS.QDCG.L25</c>.</summary>
    /// <summary>A line of Schedule D, for example <c>SD.L16</c>.</summary>
    public static string ScheduleD(int line) => $"SD.L{line}";

    public static string CapitalGainWorksheet(int line) => $"WS.QDCG.L{line}";

    public const string HsaDeduction = "F8889.HsaDeduction";
    public const string HsaTaxableDistributions = "F8889.TaxableDistributions";
    public const string HsaAdditionalTax = "F8889.AdditionalTax";

    /// <summary>A Form 8889 line for one person, for example <c>F8889.Primary.Limit</c>.</summary>
    public static string Hsa(FilerRoleConstants role, string line) => $"F8889.{role}.{line}";
}
