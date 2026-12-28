using System.Globalization;
using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.TaxEngine.Steps;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.TaxEngine.Printing;

/// <summary>The values printed on one IRS form, by key. A key is "L" and the printed line number (for example <c>L8f</c>), or a check-box key starting with "C".</summary>
public sealed class PrintedForm
{
    public PrintedForm(TaxFormConstants form, string instance = "")
    {
        Form = form;
        Instance = instance;
    }

    public TaxFormConstants Form { get; }

    /// <summary>Which copy of the form this is when a return needs several (Form 8889 for each spouse); empty otherwise.</summary>
    public string Instance { get; }

    /// <summary>For Schedule EIC: positions in the return's dependent list of the children shown, in column order. The packet assembler adds each child's name, SSN and relationship.</summary>
    public List<int> DependentIndexes { get; } = [];

    public Dictionary<string, string> Text { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Checked { get; } = new(StringComparer.Ordinal);
}

/// <summary>A return needs a form the app cannot print yet. The message names the form and never holds taxpayer data.</summary>
public sealed class FormNotPrintableException : Exception
{
    public FormNotPrintableException(string message) : base(message)
    {
    }
}

/// <summary>
/// Turns the engine's worksheet into the line values printed on each 2025 IRS form. Every figure comes from the engine
/// or is a sum or a copy of engine figures that the form itself prescribes; nothing is recalculated with a different rule.
/// A form the return needs but this class cannot fill throws <see cref="FormNotPrintableException"/>, so a packet is never
/// printed with a missing attachment.
/// </summary>
public static class FormLineBuilder
{
    public static IReadOnlyList<PrintedForm> Build(ReturnInput input, IReadOnlyList<WorksheetLine> worksheet, TaxYearRules rules)
    {
        var lines = worksheet.ToDictionary(l => l.LineId, l => l.Amount, StringComparer.Ordinal);
        decimal L(string id) => lines.GetValueOrDefault(id);
        bool Has(string id) => lines.ContainsKey(id);

        var docs = input.IncomeDocuments ?? IncomeDocumentsInput.None;
        var forms = new List<PrintedForm>();

        // Forms this return needs but the app cannot print yet.
        if (L(LineIds.TaxableInterest) > rules.InvestmentIncome.ScheduleBThreshold || L(LineIds.OrdinaryDividends) > rules.InvestmentIncome.ScheduleBThreshold)
            throw new FormNotPrintableException("Schedule B (interest and dividends over $1,500) is needed but cannot be printed yet.");
        if (Has(LineIds.ScheduleD(7)))
            throw new FormNotPrintableException("Schedule D (stock sales or a capital loss carryover) is needed but cannot be printed yet.");
        if (L(LineIds.DependentCareExpenses) > 0m || L(LineIds.DependentCareCredit) > 0m)
            throw new FormNotPrintableException("Form 2441 (child and dependent care) is needed but cannot be printed yet.");
        if (L(LineIds.EducationAotc) > 0m || L(LineIds.EducationLlc) > 0m)
            throw new FormNotPrintableException("Form 8863 (education credits) is needed but cannot be printed yet.");

        var wages = L(LineIds.Wages);
        var agi = L(LineIds.AdjustedGrossIncome);
        var tax = L(LineIds.Tax);
        var ctc = L(LineIds.NonrefundableCredit);
        var care = L(LineIds.DependentCareCredit);
        var education = L(LineIds.EducationNonrefundable);
        var savers = L(LineIds.SaversCredit);
        var schedule3Credits = care + education + savers;
        var excessSs = L(LineIds.ExcessSocialSecurity);
        var earlyTax = L(LineIds.EarlyDistributionTax);
        var hsaTax = L(LineIds.HsaAdditionalTax);
        var additionalMedicare = L(LineIds.AdditionalMedicareTax);
        var schedule2Total = earlyTax + hsaTax + additionalMedicare;
        var unemployment = L(LineIds.Unemployment);
        var hsaIncome = L(LineIds.HsaTaxableDistributions);
        var educator = L(LineIds.EducatorExpenses);
        var hsaDeduction = L(LineIds.HsaDeduction);
        var penalty = L(LineIds.EarlyWithdrawalPenalty);
        var iraDeduction = L(LineIds.IraDeduction);
        var studentLoan = L(LineIds.StudentLoanInterestDeduction);
        var sch1Income = unemployment + hsaIncome;
        var sch1Adjustments = educator + hsaDeduction + penalty + iraDeduction + studentLoan;

        var needSchedule1 = sch1Income != 0m || sch1Adjustments != 0m;
        var needSchedule2 = schedule2Total != 0m;
        var needSchedule3 = schedule3Credits != 0m || excessSs != 0m;
        var needSchedule1A = L(LineIds.Schedule1ATotal) != 0m;
        var needSchedule8812 = L(LineIds.CreditAfterPhaseOut) != 0m || L(LineIds.QualifyingChildren) + L(LineIds.OtherDependents) > 0m;
        var needForm8959 = additionalMedicare != 0m || L(LineIds.AdditionalMedicareTaxWithheld) != 0m;

        // ---- Form 1040 ----
        var f1040 = new PrintedForm(TaxFormConstants.Form1040);
        forms.Add(f1040);
        Put(f1040, "L1a", wages);
        Put(f1040, "L1z", wages, always: true);
        Put(f1040, "L2a", L(LineIds.TaxExemptInterest));
        Put(f1040, "L2b", L(LineIds.TaxableInterest));
        Put(f1040, "L3a", L(LineIds.QualifiedDividends));
        Put(f1040, "L3b", L(LineIds.OrdinaryDividends));
        Put(f1040, "L4a", L(LineIds.IraGross));
        Put(f1040, "L4b", L(LineIds.IraTaxable));
        Put(f1040, "L5a", L(LineIds.PensionGross));
        Put(f1040, "L5b", L(LineIds.PensionTaxable));
        Put(f1040, "L6a", L(LineIds.SocialSecurityBenefits));
        Put(f1040, "L6b", L(LineIds.TaxableSocialSecurity));
        Put(f1040, "L7a", L(LineIds.CapitalGainOrLoss));
        if (L(LineIds.CapitalGainDistributions) > 0m)
            f1040.Checked.Add("C7b.ScheduleDNotRequired");
        if (docs.Retirement.Any(r => r.IsIra && r.Code == RetirementDistributionCodeConstants.Rollover))
            f1040.Checked.Add("C4c.Rollover");
        if (docs.Retirement.Any(r => !r.IsIra && r.Code == RetirementDistributionCodeConstants.Rollover))
            f1040.Checked.Add("C5c.Rollover");
        Put(f1040, "L8", sch1Income, always: needSchedule1);
        Put(f1040, "L9", L(LineIds.TotalIncome), always: true);
        Put(f1040, "L10", sch1Adjustments, always: needSchedule1);
        Put(f1040, "L11a", agi, always: true);
        Put(f1040, "L11b", agi, always: true);
        if (input.Filers.Any(f => f.CanBeClaimedAsDependent))
            f1040.Checked.Add("C12a.YouDependent");
        foreach (var filer in input.Filers)
        {
            var spouse = filer.Role == FilerRoleConstants.Spouse;
            if (StepHelpers.IsSenior(filer, input.TaxYear, rules)) f1040.Checked.Add(spouse ? "C12d.SpouseSenior" : "C12d.YouSenior");
            if (filer.IsBlind) f1040.Checked.Add(spouse ? "C12d.SpouseBlind" : "C12d.YouBlind");
        }

        Put(f1040, "L12e", L(LineIds.StandardDeduction), always: true);
        Put(f1040, "L13b", L(LineIds.Schedule1ADeduction));
        Put(f1040, "L14", L(LineIds.TotalDeductions), always: true);
        Put(f1040, "L15", L(LineIds.TaxableIncome), always: true);
        Put(f1040, "L16", tax, always: true);
        Put(f1040, "L17", 0m, always: needSchedule2);
        Put(f1040, "L18", tax, always: true);
        Put(f1040, "L19", ctc);
        Put(f1040, "L20", schedule3Credits, always: needSchedule3);
        Put(f1040, "L21", ctc + schedule3Credits);
        Put(f1040, "L22", Math.Max(0m, tax - ctc - schedule3Credits), always: true);
        Put(f1040, "L23", schedule2Total, always: needSchedule2);
        Put(f1040, "L24", L(LineIds.TotalTax), always: true);

        var w2Withholding = input.W2s.Sum(w => w.Box2FederalTaxWithheld);
        var otherWithholding = L(LineIds.Withholding) - w2Withholding;
        var additionalMedicareWithheld = L(LineIds.AdditionalMedicareWithholding);
        Put(f1040, "L25a", w2Withholding);
        Put(f1040, "L25b", otherWithholding);
        Put(f1040, "L25c", additionalMedicareWithheld);
        Put(f1040, "L25d", w2Withholding + otherWithholding + additionalMedicareWithheld, always: true);
        Put(f1040, "L26", L(LineIds.EstimatedPayments));
        Put(f1040, "L27a", L(LineIds.EarnedIncomeCreditPayment));
        Put(f1040, "L28", L(LineIds.AdditionalChildTaxCredit));
        Put(f1040, "L29", L(LineIds.EducationRefundableAotcPayment));
        Put(f1040, "L31", excessSs, always: needSchedule3);
        var otherPayments = L(LineIds.EarnedIncomeCreditPayment) + L(LineIds.AdditionalChildTaxCredit) + L(LineIds.EducationRefundableAotcPayment) + excessSs;
        Put(f1040, "L32", otherPayments, always: true);
        Put(f1040, "L33", L(LineIds.TotalPayments), always: true);
        Put(f1040, "L34", L(LineIds.Refund), always: L(LineIds.Refund) > 0m);
        Put(f1040, "L35a", L(LineIds.Refund));
        Put(f1040, "L37", L(LineIds.AmountOwed), always: L(LineIds.AmountOwed) > 0m);
        f1040.Checked.Add("C.DigitalAssets.No");

        // ---- Schedule 1 ----
        if (needSchedule1)
        {
            var s1 = new PrintedForm(TaxFormConstants.Schedule1);
            forms.Add(s1);
            Put(s1, "L7", unemployment);
            Put(s1, "L8f", hsaIncome);
            Put(s1, "L9", hsaIncome, always: sch1Income != 0m);
            Put(s1, "L10", sch1Income, always: true);
            Put(s1, "L11", educator);
            Put(s1, "L13", hsaDeduction);
            Put(s1, "L18", penalty);
            Put(s1, "L20", iraDeduction);
            Put(s1, "L21", studentLoan);
            Put(s1, "L26", sch1Adjustments, always: true);
        }

        // ---- Schedule 2 ----
        if (needSchedule2)
        {
            var s2 = new PrintedForm(TaxFormConstants.Schedule2);
            forms.Add(s2);
            Put(s2, "L3", 0m, always: true);
            Put(s2, "L8", earlyTax);
            if (earlyTax > 0m)
                s2.Checked.Add("C8.Form5329NotRequired");
            Put(s2, "L11", additionalMedicare);
            Put(s2, "L17c", hsaTax);
            Put(s2, "L18", hsaTax, always: hsaTax != 0m);
            Put(s2, "L21", schedule2Total, always: true);
        }

        // ---- Schedule 3 ----
        if (needSchedule3)
        {
            var s3 = new PrintedForm(TaxFormConstants.Schedule3);
            forms.Add(s3);
            Put(s3, "L2", care);
            Put(s3, "L3", education);
            Put(s3, "L4", savers);
            Put(s3, "L8", schedule3Credits, always: true);
            Put(s3, "L11", excessSs);
            Put(s3, "L15", excessSs, always: true);
        }

        // ---- Schedule EIC ----
        if (L(LineIds.EarnedIncomeCreditPayment) > 0m && L(LineIds.EicQualifyingChildren) > 0m)
            forms.Add(ScheduleEic(input, rules));

        // ---- Schedule 1-A ----
        if (needSchedule1A)
            forms.Add(Schedule1A(input, rules, agi, L));

        // ---- Schedule 8812 ----
        if (needSchedule8812)
            forms.Add(Schedule8812(input, rules, agi, L));

        // ---- Form 8959 ----
        if (needForm8959)
            forms.Add(Form8959(input, rules, L));

        // ---- Form 8880 ----
        if (L(LineIds.SaversCreditContributions) > 0m && L(LineIds.SaversCreditRate) > 0m)
            forms.Add(Form8880(input, rules, agi, L));

        // ---- Form 8889 (one per spouse with an HSA) ----
        var accounts = (input.HsaAccounts ?? []).OrderBy(a => a.Role).ToList();
        if (accounts.Count == 2 && accounts.Any(a => a.MonthlyCoverage.Contains(HsaCoverageConstants.Family)))
            throw new FormNotPrintableException("Form 8889 for two spouses who each have an HSA and share family coverage is needed but cannot be printed yet.");
        foreach (var account in accounts)
            forms.Add(Form8889(input, account, rules, L));

        return forms;
    }

    private static PrintedForm ScheduleEic(ReturnInput input, TaxYearRules rules)
    {
        var f = new PrintedForm(TaxFormConstants.ScheduleEic);
        var eitc = rules.Eitc;
        var oldestFiler = input.Filers.Min(x => x.DateOfBirth);
        var column = 0;
        foreach (var index in EarnedIncomeCreditStep.QualifyingChildIndexes(input, rules).Take(eitc.MaxChildrenCounted))
        {
            column++;
            var d = input.Dependents[index];
            f.DependentIndexes.Add(index);

            var year = d.DateOfBirth.Year.ToString(CultureInfo.InvariantCulture);
            for (var k = 0; k < 4; k++)
                f.Text[$"Year{column}.{k + 1}"] = year[k].ToString();

            // Line 3: a child under the age limit who is younger than the filer skips lines 4a and 4b.
            var underAgeLimit = d.DateOfBirth > new DateOnly(input.TaxYear - eitc.ChildAgeLimit - 1, 12, 31) && d.DateOfBirth > oldestFiler;
            if (!underAgeLimit)
            {
                var studentUnderLimit = d.IsFullTimeStudent && d.DateOfBirth > new DateOnly(input.TaxYear - eitc.StudentAgeLimit - 1, 12, 31) && d.DateOfBirth > oldestFiler;
                if (studentUnderLimit)
                {
                    f.Checked.Add($"C4a.{column}.Yes");
                }
                else
                {
                    f.Checked.Add($"C4a.{column}.No");
                    f.Checked.Add($"C4b.{column}.Yes");
                }
            }

            f.Text[$"Months{column}"] = Math.Min(12, d.MonthsLivedWithFiler).ToString(CultureInfo.InvariantCulture);
        }

        return f;
    }

    private static PrintedForm Schedule1A(ReturnInput input, TaxYearRules rules, decimal agi, Func<string, decimal> L)
    {
        var f = new PrintedForm(TaxFormConstants.Schedule1A);
        var status = input.FilingStatus;
        Put(f, "L1", agi, always: true);
        Put(f, "L2e", 0m, always: true);
        Put(f, "L3", agi, always: true);

        var tipsDeduction = L(LineIds.TipsDeduction);
        var tips = input.W2s.Sum(w => w.Box12Entries.Where(e => e.Code == Box12CodeConstants.TP).Sum(e => e.Amount));
        if (tips > 0m)
        {
            Put(f, "L4a", tips);
            Put(f, "L4c", tips, always: true);
            Put(f, "L6", tips, always: true);
            Ladder(f, rules.QualifiedTips, status, agi, tips, first: 7, magiLine: 8, thresholdLine: 9, subtractLine: 10, stepsLine: 11, reductionLine: 12, resultLine: 13);
            Ensure(f, "L13", tipsDeduction);
        }

        var overtimeDeduction = L(LineIds.OvertimeDeduction);
        var overtime = StepHelpers.SumBox12(input, Box12CodeConstants.TT);
        if (overtime > 0m)
        {
            Put(f, "L14a", overtime);
            Put(f, "L14c", overtime, always: true);
            Ladder(f, rules.QualifiedOvertime, status, agi, overtime, first: 15, magiLine: 16, thresholdLine: 17, subtractLine: 18, stepsLine: 19, reductionLine: 20, resultLine: 21);
            Ensure(f, "L21", overtimeDeduction);
        }

        var seniorDeduction = L(LineIds.SeniorDeduction);
        if (seniorDeduction > 0m)
        {
            var senior = rules.SeniorDeduction;
            var threshold = senior.PhaseOutThreshold.For(status);
            Put(f, "L31", agi, always: true);
            Put(f, "L32", threshold, always: true);
            decimal reduction = 0m;
            if (agi > threshold)
            {
                Put(f, "L33", agi - threshold, always: true);
                reduction = ReturnWorksheet.Round(senior.PhaseOutRate * (agi - threshold));
                Put(f, "L34", reduction, always: true);
            }

            var perPerson = Math.Max(0m, senior.PerFiler - reduction);
            Put(f, "L35", perPerson, always: true);
            var primary = input.Filers.FirstOrDefault(x => x.Role == FilerRoleConstants.Primary);
            var spouse = input.Filers.FirstOrDefault(x => x.Role == FilerRoleConstants.Spouse);
            if (primary is not null && StepHelpers.IsSenior(primary, input.TaxYear, rules)) Put(f, "L36a", perPerson, always: true);
            if (spouse is not null && StepHelpers.IsSenior(spouse, input.TaxYear, rules)) Put(f, "L36b", perPerson, always: true);
            Put(f, "L37", seniorDeduction, always: true);
        }

        Put(f, "L38", L(LineIds.Schedule1ATotal), always: true);
        return f;
    }

    /// <summary>The cap-and-phase-out lines shared by the tips and overtime parts of Schedule 1-A.</summary>
    private static void Ladder(PrintedForm f, CappedDeductionRules rule, FilingStatusConstants status, decimal magi, decimal amount,
        int first, int magiLine, int thresholdLine, int subtractLine, int stepsLine, int reductionLine, int resultLine)
    {
        var cap = rule.Cap.For(status);
        var capped = Math.Min(amount, cap);
        var threshold = rule.PhaseOutThreshold.For(status);
        Put(f, $"L{first}", capped, always: true);
        Put(f, $"L{magiLine}", magi, always: true);
        Put(f, $"L{thresholdLine}", threshold, always: true);
        var over = magi - threshold;
        if (over <= 0m)
        {
            Put(f, $"L{resultLine}", capped, always: true);
            return;
        }

        Put(f, $"L{subtractLine}", over, always: true);
        var steps = Math.Floor(over / rule.PhaseOutStepAmount);
        Put(f, $"L{stepsLine}", steps, always: true);
        var reduction = steps * rule.PhaseOutReductionPerStep;
        Put(f, $"L{reductionLine}", reduction, always: true);
        Put(f, $"L{resultLine}", Math.Max(0m, capped - reduction), always: true);
    }

    private static PrintedForm Schedule8812(ReturnInput input, TaxYearRules rules, decimal agi, Func<string, decimal> L)
    {
        var f = new PrintedForm(TaxFormConstants.Schedule8812);
        var ctc = rules.ChildTaxCredit;
        var children = L(LineIds.QualifyingChildren);
        var others = L(LineIds.OtherDependents);
        var status = input.FilingStatus;

        Put(f, "L1", agi, always: true);
        Put(f, "L2d", 0m, always: true);
        Put(f, "L3", agi, always: true);
        Put(f, "L4", children, always: true);
        Put(f, "L5", children * ctc.CreditPerChild, always: true);
        Put(f, "L6", others, always: true);
        Put(f, "L7", others * ctc.CreditPerOtherDependent, always: true);
        var before = L(LineIds.CreditBeforePhaseOut);
        Put(f, "L8", before, always: true);
        var threshold = ctc.PhaseOutThreshold.For(status);
        Put(f, "L9", threshold, always: true);
        var over = agi - threshold;
        var reduction = L(LineIds.CreditBeforePhaseOut) - L(LineIds.CreditAfterPhaseOut);
        var rounded = over > 0m ? Math.Ceiling(over / ctc.PhaseOutStepAmount) * ctc.PhaseOutStepAmount : 0m;
        Put(f, "L10", rounded, always: true);
        Put(f, "L11", rounded * ctc.PhaseOutReductionPerStep / ctc.PhaseOutStepAmount, always: true);
        var afterPhaseOut = L(LineIds.CreditAfterPhaseOut);
        if (afterPhaseOut <= 0m)
        {
            f.Checked.Add("C12.No");
            return f;
        }

        f.Checked.Add("C12.Yes");
        Put(f, "L12", afterPhaseOut, always: true);
        var nonrefundable = L(LineIds.NonrefundableCredit);
        var tax = L(LineIds.Tax) - L(LineIds.DependentCareCredit) - L(LineIds.EducationNonrefundable) - L(LineIds.SaversCredit);
        Put(f, "L13", Math.Max(0m, tax), always: true);
        Put(f, "L14", nonrefundable, always: true);

        var remaining = afterPhaseOut - nonrefundable;
        if (remaining <= 0m || children <= 0m)
            return f;

        var perChildCap = children * ctc.RefundablePerChild;
        var line17 = Math.Min(remaining, perChildCap);
        Put(f, "L16a", remaining, always: true);
        Put(f, "L16b.Count", children, always: true);
        Put(f, "L16b", perChildCap, always: true);
        Put(f, "L17", line17, always: true);
        var earned = input.W2s.Sum(w => w.Box1Wages);
        Put(f, "L18a", earned, always: true);
        var excess = Math.Max(0m, earned - ctc.EarnedIncomeFloor);
        f.Checked.Add(excess > 0m ? "C19.Yes" : "C19.No");
        if (excess > 0m) Put(f, "L19", excess, always: true);
        var line20 = ReturnWorksheet.Round(ctc.EarnedIncomeRate * excess);
        Put(f, "L20", line20, always: true);

        var line27 = L(LineIds.AdditionalChildTaxCreditAmount);
        f.Checked.Add(children >= ctc.ThreeChildMinimum ? "C20Next.Yes" : "C20Next.No");
        if (children >= ctc.ThreeChildMinimum && line20 < line17)
        {
            var payroll = input.W2s.Sum(w => w.Box4SocialSecurityTaxWithheld + w.Box6MedicareTaxWithheld);
            Put(f, "L21", payroll, always: true);
            Put(f, "L22", 0m, always: true);
            Put(f, "L23", payroll, always: true);
            var credits = L(LineIds.EarnedIncomeCredit) + L(LineIds.ExcessSocialSecurity);
            Put(f, "L24", credits, always: true);
            var line25 = Math.Max(0m, payroll - credits);
            Put(f, "L25", line25, always: true);
            Put(f, "L26", Math.Max(line20, line25), always: true);
        }

        Put(f, "L27", line27, always: true);
        return f;
    }

    private static PrintedForm Form8959(ReturnInput input, TaxYearRules rules, Func<string, decimal> L)
    {
        var f = new PrintedForm(TaxFormConstants.Form8959);
        var wages = L(LineIds.MedicareWages);
        Put(f, "L1", wages, always: true);
        Put(f, "L4", wages, always: true);
        Put(f, "L5", L(LineIds.MedicareThreshold), always: true);
        Put(f, "L6", L(LineIds.MedicareWagesOverThreshold), always: true);
        Put(f, "L7", L(LineIds.AdditionalMedicareTax), always: true);
        Put(f, "L18", L(LineIds.AdditionalMedicareTax), always: true);
        Put(f, "L19", L(LineIds.MedicareTaxWithheld), always: true);
        Put(f, "L20", wages, always: true);
        Put(f, "L21", L(LineIds.RegularMedicareTax), always: true);
        Put(f, "L22", L(LineIds.AdditionalMedicareTaxWithheld), always: true);
        Put(f, "L24", L(LineIds.AdditionalMedicareTaxWithheld), always: true);
        return f;
    }

    private static PrintedForm Form8880(ReturnInput input, TaxYearRules rules, decimal agi, Func<string, decimal> L)
    {
        var f = new PrintedForm(TaxFormConstants.Form8880);
        decimal total = 0m;
        foreach (var filer in input.Filers)
        {
            var column = filer.Role == FilerRoleConstants.Spouse ? "Spouse" : "You";
            var person = SaversCreditStep.Person(input, filer, rules);
            if (person is null) continue;

            Put(f, $"L1.{column}", person.Ira);
            Put(f, $"L2.{column}", person.Deferrals);
            Put(f, $"L3.{column}", person.Ira + person.Deferrals, always: true);
            Put(f, $"L4.{column}", person.Distributions);
            Put(f, $"L5.{column}", person.Net, always: true);
            Put(f, $"L6.{column}", person.Counted, always: true);
            total += person.Counted;
        }

        Put(f, "L7", total, always: true);
        Put(f, "L8", agi, always: true);
        var rate = L(LineIds.SaversCreditRate) / 100m;
        // The form prints "x 0." and the filer writes the digit after the decimal point.
        f.Text["L9"] = (rate * 10m).ToString("0", CultureInfo.InvariantCulture);
        Put(f, "L10", L(LineIds.SaversCreditBeforeLimit), always: true);
        var limit = Math.Max(0m, L(LineIds.Tax) - L(LineIds.DependentCareCredit) - L(LineIds.EducationNonrefundable));
        Put(f, "L11", limit, always: true);
        Put(f, "L12", L(LineIds.SaversCredit), always: true);
        return f;
    }

    private static PrintedForm Form8889(ReturnInput input, HsaInput account, TaxYearRules rules, Func<string, decimal> L)
    {
        var role = account.Role;
        var f = new PrintedForm(TaxFormConstants.Form8889, role.ToString());
        var family = account.MonthlyCoverage.Contains(HsaCoverageConstants.Family);
        f.Checked.Add(family ? "C1.Family" : "C1.SelfOnly");

        Put(f, "L2", L(LineIds.Hsa(role, "Personal")));
        var baseLimit = L(LineIds.Hsa(role, "BaseLimit"));
        var catchUp = L(LineIds.Hsa(role, "CatchUp"));
        Put(f, "L3", baseLimit, always: true);
        Put(f, "L5", baseLimit, always: true);
        Put(f, "L6", baseLimit, always: true);
        Put(f, "L7", catchUp);
        Put(f, "L8", baseLimit + catchUp, always: true);
        var employer = L(LineIds.Hsa(role, "Employer"));
        Put(f, "L9", employer);
        Put(f, "L11", employer, always: true);
        Put(f, "L12", Math.Max(0m, baseLimit + catchUp - employer), always: true);
        Put(f, "L13", L(LineIds.Hsa(role, "Deduction")), always: true);

        var distributions = L(LineIds.Hsa(role, "Distributions"));
        if (distributions > 0m)
        {
            Put(f, "L14a", distributions, always: true);
            Put(f, "L14c", distributions, always: true);
            Put(f, "L15", L(LineIds.Hsa(role, "Expenses")), always: true);
            var taxable = L(LineIds.Hsa(role, "Taxable"));
            Put(f, "L16", taxable, always: true);
            if (taxable > 0m)
            {
                if (L(LineIds.Hsa(role, "AdditionalTax")) == 0m)
                    f.Checked.Add("C17a.Exception");
                Put(f, "L17b", L(LineIds.Hsa(role, "AdditionalTax")), always: true);
            }
        }

        return f;
    }

    private static void Ensure(PrintedForm f, string key, decimal engineValue)
    {
        if (!f.Text.TryGetValue(key, out var printed) || printed != Format(engineValue))
            throw new InvalidOperationException($"{f.Form} {key} printed {printed ?? "(nothing)"} but the engine computed {Format(engineValue)}.");
    }

    internal static string Format(decimal amount)
        => Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

    private static void Put(PrintedForm form, string key, decimal amount, bool always = false)
    {
        if (amount != 0m || always)
            form.Text[key] = Format(amount);
    }
}
