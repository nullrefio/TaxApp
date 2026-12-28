using Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Models;
using NodaTime;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Utilities;

internal static class Extensions
{
    public static BrowserSessionModel ToModel(this DbEntity.BrowserSession session, IEnumerable<DbEntity.BrowserSessionW2> w2List) => new()
    {
        ExpiresTimestamp = session.ExpiresTimestamp.ToLocalDateTime(),
        IsClaimed = session.UserAccountId is not null,
        Answers = session.Answers.ToModel(),
        W2List = w2List.Select(x => x.ToModel()).ToList(),
    };

    public static BrowserSessionAnswersModel ToModel(this DbEntity.BrowserSessionAnswers answers) => new()
    {
        YesNo = new Dictionary<string, bool>(answers.YesNo),
        JobCount = answers.JobCount,
    };

    public static DbEntity.StoredW2 ToEntity(this BrowserSessionW2CreateModel m) => new()
    {
        TaxYear = m.TaxYear,
        EmployeeFirstName = m.EmployeeFirstName,
        EmployeeMiddleInitial = m.EmployeeMiddleInitial,
        EmployeeLastName = m.EmployeeLastName,
        EmployeeAddressLine1 = m.EmployeeAddressLine1,
        EmployeeCity = m.EmployeeCity,
        EmployeeState = m.EmployeeState,
        EmployeePostalCode = m.EmployeePostalCode,
        EmployerName = m.EmployerName,
        EmployerEin = m.EmployerEin,
        EmployerAddressLine1 = m.EmployerAddressLine1,
        EmployerCityStateZip = m.EmployerCityStateZip,
        Box1Wages = m.Box1Wages,
        Box2FederalTaxWithheld = m.Box2FederalTaxWithheld,
        Box3SocialSecurityWages = m.Box3SocialSecurityWages,
        Box4SocialSecurityTaxWithheld = m.Box4SocialSecurityTaxWithheld,
        Box5MedicareWages = m.Box5MedicareWages,
        Box6MedicareTaxWithheld = m.Box6MedicareTaxWithheld,
        Box7SocialSecurityTips = m.Box7SocialSecurityTips,
        Box8AllocatedTips = m.Box8AllocatedTips,
        Box10DependentCareBenefits = m.Box10DependentCareBenefits,
        Box12Entries = m.Box12Entries.Select(e => new DbEntity.StoredBox12Entry { Code = e.Code, Amount = e.Amount }).ToList(),
        IsStatutoryEmployee = m.IsStatutoryEmployee,
        HasRetirementPlan = m.HasRetirementPlan,
        HasThirdPartySickPay = m.HasThirdPartySickPay,
    };

    public static BrowserSessionW2Model ToModel(this DbEntity.BrowserSessionW2 row)
    {
        var s = row.Parsed;
        return new BrowserSessionW2Model
        {
            BrowserSessionW2Id = row.Id,
            TaxYear = s.TaxYear,
            EmployeeFirstName = s.EmployeeFirstName,
            EmployeeMiddleInitial = s.EmployeeMiddleInitial,
            EmployeeLastName = s.EmployeeLastName,
            EmployeeAddressLine1 = s.EmployeeAddressLine1,
            EmployeeCity = s.EmployeeCity,
            EmployeeState = s.EmployeeState,
            EmployeePostalCode = s.EmployeePostalCode,
            EmployerName = s.EmployerName,
            EmployerEin = s.EmployerEin,
            EmployerAddressLine1 = s.EmployerAddressLine1,
            EmployerCityStateZip = s.EmployerCityStateZip,
            Box1Wages = s.Box1Wages,
            Box2FederalTaxWithheld = s.Box2FederalTaxWithheld,
            Box3SocialSecurityWages = s.Box3SocialSecurityWages,
            Box4SocialSecurityTaxWithheld = s.Box4SocialSecurityTaxWithheld,
            Box5MedicareWages = s.Box5MedicareWages,
            Box6MedicareTaxWithheld = s.Box6MedicareTaxWithheld,
            Box7SocialSecurityTips = s.Box7SocialSecurityTips,
            Box8AllocatedTips = s.Box8AllocatedTips,
            Box10DependentCareBenefits = s.Box10DependentCareBenefits,
            Box12Entries = s.Box12Entries.Select(e => new BrowserSessionBox12CreateModel { Code = e.Code, Amount = e.Amount }).ToList(),
            IsStatutoryEmployee = s.IsStatutoryEmployee,
            HasRetirementPlan = s.HasRetirementPlan,
            HasThirdPartySickPay = s.HasThirdPartySickPay,
        };
    }
}
