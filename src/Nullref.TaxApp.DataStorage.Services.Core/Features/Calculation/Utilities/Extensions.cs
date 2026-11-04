using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Models;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;
using Nullref.TaxApp.TaxEngine.Input;
using Nullref.TaxApp.TaxEngine.Worksheet;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Utilities;

public static class Extensions
{
    /// <summary>Maps a return loaded with WithTaxReturnIncludes to the engine's plain input records.</summary>
    public static ReturnInput ToEngineInput(this DbEntity.TaxReturn item)
    {
        var rolesById = item.FilerList.ToDictionary(f => f.Id, f => f.Role);

        return new ReturnInput(
            item.TaxYear,
            item.FilingStatus,
            item.FilerList.OrderBy(f => f.Role)
                .Select(f => new FilerInput(f.Role, f.DateOfBirth.AsDateOnly(), f.IsBlind,
                    f.CanBeClaimedAsDependent, f.IsEligibleEducator, f.EducatorExpenses, f.IsFullTimeStudent, f.HasWorkValidSsn,
                    ToEducation(f.EducationExpenses, f.EducationTaxFreeAssistance, f.EducationClaimsAotc))).ToList(),
            item.DependentList.OrderBy(d => d.DateOfBirth).ThenBy(d => d.FirstName)
                .Select(d => new DependentInput(d.DateOfBirth.AsDateOnly(), d.Relationship, d.MonthsLivedWithFiler, d.HasWorkValidSsn,
                    d.IsFullTimeStudent, d.IsPermanentlyDisabled, d.CouldBeClaimedByOther,
                    ToEducation(d.EducationExpenses, d.EducationTaxFreeAssistance, d.EducationClaimsAotc), d.DependentCareExpenses)).ToList(),
            item.W2List.OrderBy(w => rolesById[w.FilerId])
                .Select(w => new W2Input(
                    rolesById[w.FilerId],
                    w.Box1Wages, w.Box2FederalTaxWithheld, w.Box4SocialSecurityTaxWithheld, w.Box5MedicareWages, w.Box6MedicareTaxWithheld,
                    w.Box7SocialSecurityTips, w.Box8AllocatedTips, w.Box10DependentCareBenefits,
                    w.IsStatutoryEmployee, w.Box14bOccupationCode,
                    w.W2Box12EntryList.OrderBy(e => e.Code).Select(e => new Box12Input(e.Code, e.Amount)).ToList(),
                    w.IsRetirementPlan)).ToList(),
            item.CharitableCashGifts,
            item.EstimatedPayments,
            item.SpouseYearOfDeath,
            item.FilerList.Where(f => f.HasHsa).OrderBy(f => f.Role)
                .Select(f => new HsaInput(
                    f.Role,
                    f.HsaMonthlyCoverage.Select(c => (HsaCoverageConstants)(c - '0')).ToList(),
                    f.HsaPersonalContributions, f.HsaDistributions, f.HsaQualifiedExpensesPaid,
                    f.HsaFamilyLimitShare, f.HsaIsDisabled)).ToList(),
            item.ToIncomeDocuments(rolesById),
            item.FilerList.Where(f => f.TraditionalIraContribution > 0m || f.RothIraContribution > 0m || f.RetirementDistributionsTestingPeriod > 0m).OrderBy(f => f.Role)
                .Select(f => new RetirementSavingInput(f.Role, f.TraditionalIraContribution, f.RothIraContribution, f.RetirementDistributionsTestingPeriod)).ToList(),
            item.StudentLoanInterest,
            item.ShortTermCapitalLossCarryover,
            item.LongTermCapitalLossCarryover);
    }

    private static EducationInput? ToEducation(decimal expenses, decimal assistance, bool claimsAotc)
        => expenses > 0m ? new EducationInput(expenses, assistance, claimsAotc) : null;

    private static IncomeDocumentsInput ToIncomeDocuments(this DbEntity.TaxReturn item, Dictionary<Guid, FilerRoleConstants> rolesById)
    {
        var documents = item.IncomeDocumentList.OrderBy(d => rolesById[d.FilerId]).ThenBy(d => d.PayerName).ToList();
        IEnumerable<DbEntity.IncomeDocument> Of(IncomeDocumentKindConstants kind) => documents.Where(d => d.Kind == kind);

        return new IncomeDocumentsInput(
            Of(IncomeDocumentKindConstants.Interest)
                .Select(d => new InterestInput(rolesById[d.FilerId], d.TaxableInterest, d.TaxExemptInterest, d.EarlyWithdrawalPenalty, d.FederalTaxWithheld)).ToList(),
            Of(IncomeDocumentKindConstants.Dividends)
                .Select(d => new DividendInput(rolesById[d.FilerId], d.OrdinaryDividends, d.QualifiedDividends, d.CapitalGainDistributions, d.FederalTaxWithheld)).ToList(),
            Of(IncomeDocumentKindConstants.SocialSecurity)
                .Select(d => new SocialSecurityInput(rolesById[d.FilerId], d.NetBenefits, d.FederalTaxWithheld)).ToList(),
            Of(IncomeDocumentKindConstants.Retirement)
                .Select(d => new RetirementDistributionInput(rolesById[d.FilerId], d.IsIra, d.GrossDistribution, d.TaxableAmount, d.FederalTaxWithheld, d.DistributionCode)).ToList(),
            Of(IncomeDocumentKindConstants.Unemployment)
                .Select(d => new UnemploymentInput(rolesById[d.FilerId], d.UnemploymentAmount, d.FederalTaxWithheld)).ToList(),
            item.EligibilityAnswers.HasForeignAccountOrTrust,
            Of(IncomeDocumentKindConstants.Sale)
                .Select(d => new SaleInput(rolesById[d.FilerId], d.Proceeds, d.CostBasis, d.IsLongTerm, d.FederalTaxWithheld, d.BasisReportedToIrs, d.HasAdjustments)).ToList());
    }

    /// <summary>A SHA-256 over the engine input and the rules version; a different value means the saved calculation is stale.</summary>
    public static string ComputeInputHash(this ReturnInput input, string rulesVersion)
    {
        var json = JsonSerializer.Serialize(input) + "|" + rulesVersion;
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
    }

    public static List<DbEntity.CalculationLine> ToLines(this ReturnWorksheet sheet)
        => sheet.Lines.Select(l => new DbEntity.CalculationLine
        {
            LineId = l.LineId,
            Form = l.Form,
            Line = l.Label.Length > DbEntity.CalculationLine.MaxLengthValues.Line
                ? l.Label[..DbEntity.CalculationLine.MaxLengthValues.Line]
                : l.Label,
            Amount = l.Amount,
            Explanation = l.Explanation,
        }).ToList();

    public static CalculationModel ToModel(this DbEntity.ReturnCalculation item, bool isStale)
        => new()
        {
            CalculationId = item.Id,
            CalculatedTimestamp = item.CalculatedTimestamp.ToLocalDateTime(),
            RulesVersion = item.RulesVersion,
            IsStale = isStale,
            RefundAmount = item.RefundAmount,
            AmountOwed = item.AmountOwed,
            Lines = item.Lines.Select(l => new CalculationLineModel
            {
                LineId = l.LineId,
                Form = l.Form,
                Label = l.Line,
                Amount = l.Amount,
                Explanation = l.Explanation,
            }).ToList(),
        };
}
