using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>
/// Schedule D for the simple case: 1099-B sales with basis reported and no adjustments (lines 1a and 8a, no Form 8949),
/// capital gain distributions (line 13), and a loss carryover from last year (lines 6 and 14).
/// </summary>
internal static class ScheduleDWorksheet
{
    internal readonly record struct Result(decimal CapitalGainOrLoss, decimal NetCapitalGain, bool Filed);

    public static bool IsNeeded(ReturnInput input)
        => (input.IncomeDocuments?.SalesOrNone.Count ?? 0) > 0 || input.ShortTermCapitalLossCarryover > 0m || input.LongTermCapitalLossCarryover > 0m;

    public static Result Compute(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules, decimal capitalGainDistributions)
    {
        if (!IsNeeded(input))
            return new Result(capitalGainDistributions, capitalGainDistributions, false);

        if (input.ShortTermCapitalLossCarryover < 0m || input.LongTermCapitalLossCarryover < 0m)
            throw new ReturnInputException("A capital loss carryover is entered as a positive amount.");

        var sales = input.IncomeDocuments?.SalesOrNone ?? [];
        if (sales.Any(s => s.Proceeds < 0m || s.CostBasis < 0m || s.FederalTaxWithheld < 0m))
            throw new ReturnInputException("Amounts cannot be negative.");
        if (sales.Any(s => !s.BasisReportedToIrs || s.HasAdjustments))
            throw new RuleNotSupportedException(GateReasonConstants.CapitalGainsNeedForm8949,
                "A sale whose basis was not reported to the IRS, or that has a wash sale or another adjustment, needs Form 8949.");

        decimal Net(bool longTerm) => sales.Where(s => s.IsLongTerm == longTerm).Sum(s => s.Proceeds - s.CostBasis);

        var shortSales = sheet.Set(LineIds.ScheduleD(1), TaxFormConstants.ScheduleD, "Line 1a: short-term sales", Net(false),
            "Gain or loss on short-term 1099-B sales with basis reported (proceeds minus cost), reported without Form 8949.");
        var shortCarry = sheet.Set(LineIds.ScheduleD(6), TaxFormConstants.ScheduleD, "Line 6: short-term loss carryover", -input.ShortTermCapitalLossCarryover,
            "From last year's Capital Loss Carryover Worksheet.");
        var l7 = sheet.Set(LineIds.ScheduleD(7), TaxFormConstants.ScheduleD, "Line 7: net short-term gain or loss", shortSales + shortCarry, "Lines 1a and 6 added.");

        var longSales = sheet.Set(LineIds.ScheduleD(8), TaxFormConstants.ScheduleD, "Line 8a: long-term sales", Net(true),
            "Gain or loss on long-term 1099-B sales with basis reported, reported without Form 8949.");
        var distributions = sheet.Set(LineIds.ScheduleD(13), TaxFormConstants.ScheduleD, "Line 13: capital gain distributions", capitalGainDistributions, "Form 1099-DIV box 2a.");
        var longCarry = sheet.Set(LineIds.ScheduleD(14), TaxFormConstants.ScheduleD, "Line 14: long-term loss carryover", -input.LongTermCapitalLossCarryover,
            "From last year's Capital Loss Carryover Worksheet.");
        var l15 = sheet.Set(LineIds.ScheduleD(15), TaxFormConstants.ScheduleD, "Line 15: net long-term gain or loss", longSales + distributions + longCarry,
            "Lines 8a, 13 and 14 added.");
        var l16 = sheet.Set(LineIds.ScheduleD(16), TaxFormConstants.ScheduleD, "Line 16: combined gain or loss", l7 + l15, "Lines 7 and 15 added.");

        decimal line7;
        if (l16 >= 0m)
            line7 = l16;
        else
        {
            // Married filing separately (half the limit) is not a supported status, so the limit is the same for all.
            var limit = rules.CapitalGains.LossLimit;
            var allowed = Math.Min(-l16, limit);
            sheet.Set(LineIds.ScheduleD(21), TaxFormConstants.ScheduleD, "Line 21: capital loss deduction", allowed,
                $"The loss {StepHelpers.Money(-l16)}, up to {StepHelpers.Money(limit)}.");
            line7 = -allowed;
        }

        // The portion of the gain taxed at capital gain rates: the smaller of lines 15 and 16, when both are gains.
        var net = l15 > 0m && l16 > 0m ? Math.Min(l15, l16) : 0m;
        return new Result(line7, net, true);
    }

    /// <summary>Last year's carryover for next year: the loss not used this year, split into short and long term (Capital Loss Carryover Worksheet).</summary>
    public static (decimal Short, decimal Long) Carryover(ReturnWorksheet sheet, decimal rawTaxableIncome, decimal lossLimit)
    {
        var l7 = sheet.Get(LineIds.ScheduleD(7));
        var l15 = sheet.Get(LineIds.ScheduleD(15));
        var l16 = sheet.Get(LineIds.ScheduleD(16));
        if (l16 >= 0m)
            return (0m, 0m);

        var allowed = Math.Min(-l16, lossLimit);
        // Only the part of the deduction that actually reduced taxable income is used up.
        var used = Math.Min(allowed, Math.Max(0m, rawTaxableIncome + allowed));
        if (l7 < 0m && l15 < 0m)
            return (Math.Max(0m, -l7 - used), -l15 - Math.Max(0m, used + l7));
        if (l7 < 0m)
            return (-l16 - used, 0m);
        return (0m, -l16 - used);
    }
}
