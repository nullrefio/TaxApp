using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Steps;

/// <summary>
/// Step 3. Schedule 1-A: the tips, overtime and senior deductions, each capped and phased out on its
/// own. Modified AGI equals AGI in scope.
/// </summary>
public sealed class Schedule1AStep : ICalculationStep
{
    public string Name => "Schedule 1-A";

    public void Apply(ReturnWorksheet sheet, ReturnInput input, TaxYearRules rules)
    {
        var magi = sheet.Get(LineIds.AdjustedGrossIncome);

        var tipsAmount = QualifiedTips(input, rules);
        var tips = ApplyCapAndPhaseOut(tipsAmount, magi, input.FilingStatus, rules.QualifiedTips, out var tipsNote);
        sheet.Set(LineIds.TipsDeduction, TaxFormConstants.Schedule1A, "Qualified tips deduction", tips,
            $"W-2 box 12 code TP totals {StepHelpers.Money(tipsAmount)}. {tipsNote}");

        var overtimeAmount = StepHelpers.SumBox12(input, Box12CodeConstants.TT);
        var overtime = ApplyCapAndPhaseOut(overtimeAmount, magi, input.FilingStatus, rules.QualifiedOvertime, out var overtimeNote);
        sheet.Set(LineIds.OvertimeDeduction, TaxFormConstants.Schedule1A, "Qualified overtime deduction", overtime,
            $"W-2 box 12 code TT totals {StepHelpers.Money(overtimeAmount)}. {overtimeNote}");

        var seniors = input.Filers.Count(f => StepHelpers.IsSenior(f, input.TaxYear, rules));
        var seniorRules = rules.SeniorDeduction;
        var threshold = seniorRules.PhaseOutThreshold.For(input.FilingStatus);
        // Schedule 1-A lines 33 to 37: the reduction comes off each person's $6,000 (line 35), then lines 36a and 36b add them.
        var seniorReduction = magi > threshold ? seniorRules.PhaseOutRate * (magi - threshold) : 0m;
        var perSenior = Math.Max(0m, seniorRules.PerFiler - ReturnWorksheet.Round(seniorReduction));
        var senior = seniors == 0 ? 0m : perSenior * seniors;
        sheet.Set(LineIds.SeniorDeduction, TaxFormConstants.Schedule1A, "Senior deduction", senior,
            seniors == 0
                ? "No filer is 65 or older."
                : $"{StepHelpers.Money(seniorRules.PerFiler)} for each of {seniors} filer(s) age 65 or older, reduced by " +
                  $"{seniorRules.PhaseOutRate:P0} of income over {StepHelpers.Money(threshold)} ({StepHelpers.Money(ReturnWorksheet.Round(seniorReduction))}).");

        sheet.Set(LineIds.Schedule1ATotal, TaxFormConstants.Schedule1A, "Total Schedule 1-A deductions",
            sheet.Get(LineIds.TipsDeduction) + sheet.Get(LineIds.OvertimeDeduction) + sheet.Get(LineIds.SeniorDeduction),
            "Tips, overtime and senior deductions, carried to Form 1040.");

        sheet.Set(LineIds.Schedule1ADeduction, TaxFormConstants.Form1040, "Schedule 1-A deductions",
            sheet.Get(LineIds.Schedule1ATotal), "From Schedule 1-A.");
    }

    /// <summary>Qualified tips: code TP amounts. Each W-2 carrying TP must also carry a box 14b occupation code.</summary>
    private static decimal QualifiedTips(ReturnInput input, TaxYearRules rules)
    {
        decimal total = 0;
        foreach (var w2 in input.W2s)
        {
            var tp = w2.Box12Entries.Where(e => e.Code == Box12CodeConstants.TP).Sum(e => e.Amount);
            if (tp <= 0) continue;
            if (rules.QualifiedTips.RequiresOccupationCode && string.IsNullOrWhiteSpace(w2.Box14bOccupationCode))
                throw new ReturnInputException("A W-2 with box 12 code TP needs the tipped occupation code from box 14b.");
            total += tp;
        }

        return total;
    }

    /// <summary>
    /// The one place the cap-then-phase-out order lives: the amount is limited to the cap, then reduced
    /// by the phase-out, never below zero. Isolated so it can be changed in one place if the final
    /// Schedule 1-A instructions order these differently.
    /// </summary>
    internal static decimal ApplyCapAndPhaseOut(decimal qualified, decimal magi, FilingStatusConstants status, CappedDeductionRules rules, out string note)
    {
        var cap = rules.Cap.For(status);
        var threshold = rules.PhaseOutThreshold.For(status);
        var capped = Math.Min(qualified, cap);
        var reduction = StepHelpers.PhaseOutReduction(magi, threshold, rules.PhaseOutStepAmount, rules.PhaseOutReductionPerStep);
        var result = Math.Max(0m, capped - reduction);

        note = $"Limited to {StepHelpers.Money(cap)} ({StepHelpers.Money(capped)}), then reduced by {StepHelpers.Money(reduction)} " +
               $"({StepHelpers.Money(rules.PhaseOutReductionPerStep)} per {StepHelpers.Money(rules.PhaseOutStepAmount)} of income over {StepHelpers.Money(threshold)}).";
        return result;
    }
}
