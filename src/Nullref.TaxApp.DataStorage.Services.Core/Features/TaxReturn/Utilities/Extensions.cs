using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

public static class Extensions
{
    public static TaxReturnListModel ToListModel(this DbEntity.TaxReturn item)
        => new()
        {
            TaxReturnId = item.Id,
            TaxYear = item.TaxYear,
            Status = item.Status,
            FilingStatus = item.FilingStatus,
        };

    /// <summary>Expects the return loaded with <see cref="ReturnQueryExtensions.WithTaxReturnIncludes"/>.</summary>
    public static TaxReturnModel ToModel(this DbEntity.TaxReturn item)
    {
        var rolesById = item.FilerList.ToDictionary(f => f.Id, f => f.Role);
        return new TaxReturnModel
        {
            TaxReturnId = item.Id,
            TaxYear = item.TaxYear,
            Status = item.Status,
            FilingStatus = item.FilingStatus,
            Eligibility = item.EligibilityAnswers.ToModel(),
            IsFitConfirmed = item.EligibilityAnswers.IsFitConfirmed,
            CharitableCashGifts = item.CharitableCashGifts,
            EstimatedPayments = item.EstimatedPayments,
            StudentLoanInterest = item.StudentLoanInterest,
            ShortTermCapitalLossCarryover = item.ShortTermCapitalLossCarryover,
            LongTermCapitalLossCarryover = item.LongTermCapitalLossCarryover,
            SpouseYearOfDeath = item.SpouseYearOfDeath,
            AddressLine1 = item.AddressLine1.EmptyIsNull(),
            AddressLine2 = item.AddressLine2,
            City = item.City.EmptyIsNull(),
            State = item.State,
            PostalCode = item.PostalCode.EmptyIsNull(),
            HasDirectDeposit = item.RoutingNumberEncrypted is not null && item.AccountNumberEncrypted is not null,
            Filers = item.FilerList.OrderBy(f => f.Role).Select(f => f.ToModel()).ToList(),
            Dependents = item.DependentList.OrderBy(d => d.DateOfBirth).Select(d => d.ToModel()).ToList(),
            W2s = item.W2List.OrderBy(w => rolesById.GetValueOrDefault(w.FilerId)).Select(w => w.ToModel(rolesById.GetValueOrDefault(w.FilerId))).ToList(),
            IncomeDocuments = item.IncomeDocumentList.OrderBy(d => d.Kind).ThenBy(d => d.PayerName)
                .Select(d => d.ToModel(rolesById.GetValueOrDefault(d.FilerId))).ToList(),
        };
    }

    public static FilerModel ToModel(this DbEntity.Filer item)
        => new()
        {
            FilerId = item.Id,
            Role = item.Role,
            FirstName = item.FirstName,
            LastName = item.LastName,
            DateOfBirth = item.DateOfBirth.AsLocalDate(),
            IsBlind = item.IsBlind,
            CanBeClaimedAsDependent = item.CanBeClaimedAsDependent,
            IsEligibleEducator = item.IsEligibleEducator,
            EducatorExpenses = item.EducatorExpenses,
            IsFullTimeStudent = item.IsFullTimeStudent,
            HasWorkValidSsn = item.HasWorkValidSsn,
            TraditionalIraContribution = item.TraditionalIraContribution,
            RothIraContribution = item.RothIraContribution,
            RetirementDistributionsTestingPeriod = item.RetirementDistributionsTestingPeriod,
            EducationExpenses = item.EducationExpenses,
            EducationTaxFreeAssistance = item.EducationTaxFreeAssistance,
            EducationClaimsAotc = item.EducationClaimsAotc,
            Occupation = item.Occupation,
            Hsa = item.HasHsa
                ? new HsaModel
                {
                    MonthlyCoverage = item.HsaMonthlyCoverage.Select(c => (HsaCoverageConstants)(c - '0')).ToList(),
                    PersonalContributions = item.HsaPersonalContributions,
                    Distributions = item.HsaDistributions,
                    QualifiedExpensesPaid = item.HsaQualifiedExpensesPaid,
                    FamilyLimitShare = item.HsaFamilyLimitShare,
                    IsDisabled = item.HsaIsDisabled,
                }
                : null,
            SsnLast4 = item.SsnLast4,
        };

    public static DependentModel ToModel(this DbEntity.Dependent item)
        => new()
        {
            DependentId = item.Id,
            FirstName = item.FirstName,
            LastName = item.LastName,
            DateOfBirth = item.DateOfBirth.AsLocalDate(),
            Relationship = item.Relationship,
            MonthsLivedWithFiler = item.MonthsLivedWithFiler,
            HasWorkValidSsn = item.HasWorkValidSsn,
            IsFullTimeStudent = item.IsFullTimeStudent,
            IsPermanentlyDisabled = item.IsPermanentlyDisabled,
            CouldBeClaimedByOther = item.CouldBeClaimedByOther,
            EducationExpenses = item.EducationExpenses,
            EducationTaxFreeAssistance = item.EducationTaxFreeAssistance,
            EducationClaimsAotc = item.EducationClaimsAotc,
            DependentCareExpenses = item.DependentCareExpenses,
            SsnLast4 = item.SsnLast4,
        };

    public static IncomeDocumentModel ToModel(this DbEntity.IncomeDocument item, FilerRoleConstants filerRole)
        => new()
        {
            IncomeDocumentId = item.Id,
            FilerRole = filerRole,
            Kind = item.Kind,
            PayerName = item.PayerName,
            FederalTaxWithheld = item.FederalTaxWithheld,
            TaxableInterest = item.TaxableInterest,
            TaxExemptInterest = item.TaxExemptInterest,
            EarlyWithdrawalPenalty = item.EarlyWithdrawalPenalty,
            OrdinaryDividends = item.OrdinaryDividends,
            QualifiedDividends = item.QualifiedDividends,
            CapitalGainDistributions = item.CapitalGainDistributions,
            NetBenefits = item.NetBenefits,
            IsIra = item.IsIra,
            GrossDistribution = item.GrossDistribution,
            TaxableAmount = item.TaxableAmount,
            DistributionCode = item.DistributionCode,
            UnemploymentAmount = item.UnemploymentAmount,
            Proceeds = item.Proceeds,
            CostBasis = item.CostBasis,
            IsLongTerm = item.IsLongTerm,
            BasisReportedToIrs = item.BasisReportedToIrs,
            HasAdjustments = item.HasAdjustments,
        };

    public static W2Model ToModel(this DbEntity.W2 item, FilerRoleConstants filerRole)
        => new()
        {
            W2Id = item.Id,
            FilerRole = filerRole,
            EmployerName = item.EmployerName,
            EmployerEin = item.EmployerEin,
            Box1Wages = item.Box1Wages,
            Box2FederalTaxWithheld = item.Box2FederalTaxWithheld,
            Box3SocialSecurityWages = item.Box3SocialSecurityWages,
            Box4SocialSecurityTaxWithheld = item.Box4SocialSecurityTaxWithheld,
            Box5MedicareWages = item.Box5MedicareWages,
            Box6MedicareTaxWithheld = item.Box6MedicareTaxWithheld,
            Box7SocialSecurityTips = item.Box7SocialSecurityTips,
            Box8AllocatedTips = item.Box8AllocatedTips,
            Box10DependentCareBenefits = item.Box10DependentCareBenefits,
            IsStatutoryEmployee = item.IsStatutoryEmployee,
            IsRetirementPlan = item.IsRetirementPlan,
            Box14bOccupationCode = item.Box14bOccupationCode,
            Box12Entries = item.W2Box12EntryList.OrderBy(e => e.Code).Select(e => new Box12Model { Code = e.Code, Amount = e.Amount }).ToList(),
        };
}
