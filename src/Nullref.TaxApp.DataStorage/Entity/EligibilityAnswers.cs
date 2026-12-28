namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// The answers on the eligibility gate (wizard step 1), stored as jsonb on <see cref="TaxReturn"/>.
/// One flag per checkbox row of the gate table in the plan; a true flag stops the return with the
/// matching <see cref="GateReasonConstants"/>. The checks that read the W-2 itself are not answers and
/// are not stored here.
/// </summary>
[ModelIgnore]
public class EligibilityAnswers
{
    public readonly struct MaxLengthValues
    {
    }

    public bool HasOtherIncome { get; set; }
    public bool HasMultipleW2PerPerson { get; set; }
    public bool CanBeClaimedAsDependent { get; set; }
    public bool IsMarriedFilingSeparatelyOrSurvivingSpouse { get; set; }
    public bool IsNotResidentAllYear { get; set; }
    public bool HasMarketplaceInsurance { get; set; }
    public bool HasAdjustmentsToIncome { get; set; }
    public bool HasDependentCareCosts { get; set; }
    public bool HasEducationCredit { get; set; }
    public bool IsItemizing { get; set; }
    public bool HasNewVehicleLoanInterest { get; set; }
    public bool HasEstimatedPaymentsOrAppliedRefund { get; set; }

    /// <summary>Schedule B Part III: a foreign financial account or foreign trust. "Yes" stops the return (FBAR).</summary>
    public bool HasForeignAccountOrTrust { get; set; }

    /// <summary>The filer answered the fit check and nothing stopped the return, so it is not asked again on reopening.</summary>
    public bool IsFitConfirmed { get; set; }
}
