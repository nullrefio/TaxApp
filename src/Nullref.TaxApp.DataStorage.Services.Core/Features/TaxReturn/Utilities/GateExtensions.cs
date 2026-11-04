using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Models;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.TaxReturn.Utilities;

public static class GateExtensions
{
    /// <summary>Title and "what it would need" text come from the Display and Description attributes on the gate reason.</summary>
    public static GateStopModel ToStop(this GateReasonConstants reason)
    {
        var member = typeof(GateReasonConstants).GetField(reason.ToString())!;
        return new GateStopModel
        {
            Reason = reason,
            Title = member.GetCustomAttribute<DisplayAttribute>()?.Name ?? reason.ToString(),
            FormsNeeded = member.GetCustomAttribute<DescriptionAttribute>()?.Description ?? string.Empty,
        };
    }

    public static List<GateStopModel> ToStops(this DbEntity.EligibilityAnswers a)
    {
        var reasons = new List<GateReasonConstants>();
        if (a.HasOtherIncome) reasons.Add(GateReasonConstants.OtherIncome);
        // HasMultipleW2PerPerson no longer stops a return: several W-2s per person are supported (excess Social Security, Schedule 3).
        // CanBeClaimedAsDependent and HasEstimatedPaymentsOrAppliedRefund no longer stop a return: dependent filers
        // (single only, checked when the filers are saved) and estimated payments are supported.
        if (a.IsMarriedFilingSeparatelyOrSurvivingSpouse) reasons.Add(GateReasonConstants.MarriedFilingSeparatelyOrSurvivingSpouse);
        if (a.IsNotResidentAllYear) reasons.Add(GateReasonConstants.NotResidentAllYear);
        if (a.HasMarketplaceInsurance) reasons.Add(GateReasonConstants.MarketplaceInsurance);
        if (a.HasAdjustmentsToIncome) reasons.Add(GateReasonConstants.AdjustmentsToIncome);
        // HasDependentCareCosts and HasEducationCredit no longer stop a return: the care credit (Form 2441) and the
        // education credits (Form 8863) are supported. W-2 box 10 benefits still stop it, on the W-2.
        if (a.IsItemizing) reasons.Add(GateReasonConstants.Itemizing);
        if (a.HasNewVehicleLoanInterest) reasons.Add(GateReasonConstants.NewVehicleLoanInterest);
        if (a.HasForeignAccountOrTrust) reasons.Add(GateReasonConstants.ForeignAccountOrTrust);
        return reasons.Select(r => r.ToStop()).ToList();
    }

    public static DbEntity.EligibilityAnswers ToEntity(this EligibilityAnswersModel m)
        => new()
        {
            HasOtherIncome = m.HasOtherIncome,
            HasMultipleW2PerPerson = m.HasMultipleW2PerPerson,
            CanBeClaimedAsDependent = m.CanBeClaimedAsDependent,
            IsMarriedFilingSeparatelyOrSurvivingSpouse = m.IsMarriedFilingSeparatelyOrSurvivingSpouse,
            IsNotResidentAllYear = m.IsNotResidentAllYear,
            HasMarketplaceInsurance = m.HasMarketplaceInsurance,
            HasAdjustmentsToIncome = m.HasAdjustmentsToIncome,
            HasDependentCareCosts = m.HasDependentCareCosts,
            HasEducationCredit = m.HasEducationCredit,
            IsItemizing = m.IsItemizing,
            HasNewVehicleLoanInterest = m.HasNewVehicleLoanInterest,
            HasEstimatedPaymentsOrAppliedRefund = m.HasEstimatedPaymentsOrAppliedRefund,
            HasForeignAccountOrTrust = m.HasForeignAccountOrTrust,
        };

    public static EligibilityAnswersModel ToModel(this DbEntity.EligibilityAnswers a)
        => new()
        {
            HasOtherIncome = a.HasOtherIncome,
            HasMultipleW2PerPerson = a.HasMultipleW2PerPerson,
            CanBeClaimedAsDependent = a.CanBeClaimedAsDependent,
            IsMarriedFilingSeparatelyOrSurvivingSpouse = a.IsMarriedFilingSeparatelyOrSurvivingSpouse,
            IsNotResidentAllYear = a.IsNotResidentAllYear,
            HasMarketplaceInsurance = a.HasMarketplaceInsurance,
            HasAdjustmentsToIncome = a.HasAdjustmentsToIncome,
            HasDependentCareCosts = a.HasDependentCareCosts,
            HasEducationCredit = a.HasEducationCredit,
            IsItemizing = a.IsItemizing,
            HasNewVehicleLoanInterest = a.HasNewVehicleLoanInterest,
            HasEstimatedPaymentsOrAppliedRefund = a.HasEstimatedPaymentsOrAppliedRefund,
            HasForeignAccountOrTrust = a.HasForeignAccountOrTrust,
        };
}
