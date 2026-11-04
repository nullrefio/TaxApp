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

    public const string HsaDeduction = "F8889.HsaDeduction";
    public const string HsaTaxableDistributions = "F8889.TaxableDistributions";
    public const string HsaAdditionalTax = "F8889.AdditionalTax";

    /// <summary>A Form 8889 line for one person, for example <c>F8889.Primary.Limit</c>.</summary>
    public static string Hsa(FilerRoleConstants role, string line) => $"F8889.{role}.{line}";
}
