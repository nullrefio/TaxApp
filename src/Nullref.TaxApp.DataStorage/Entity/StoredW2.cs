namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>What was read from a W-2, stored as jsonb on <see cref="BrowserSessionW2"/>. No Social Security number at all, not even the last four digits.</summary>
[ModelIgnore]
public class StoredW2
{
    public readonly struct MaxLengthValues
    {
        public const int EmployeeFirstName = 200;
        public const int EmployeeMiddleInitial = 5;
        public const int EmployeeLastName = 200;
        public const int EmployeeAddressLine1 = 200;
        public const int EmployeeCity = 200;
        public const int EmployeeState = 2;
        public const int EmployeePostalCode = 10;
        public const int EmployerName = 200;
        public const int EmployerEin = 20;
        public const int EmployerAddressLine1 = 200;
        public const int EmployerCityStateZip = 200;
    }

    public int? TaxYear { get; set; }

    [MaxLength(MaxLengthValues.EmployeeFirstName)]
    public string EmployeeFirstName { get; set; } = string.Empty;
    [MaxLength(MaxLengthValues.EmployeeMiddleInitial)]
    public string? EmployeeMiddleInitial { get; set; }
    [MaxLength(MaxLengthValues.EmployeeLastName)]
    public string EmployeeLastName { get; set; } = string.Empty;
    [MaxLength(MaxLengthValues.EmployeeAddressLine1)]
    public string? EmployeeAddressLine1 { get; set; }
    [MaxLength(MaxLengthValues.EmployeeCity)]
    public string? EmployeeCity { get; set; }
    [MaxLength(MaxLengthValues.EmployeeState)]
    public string? EmployeeState { get; set; }
    [MaxLength(MaxLengthValues.EmployeePostalCode)]
    public string? EmployeePostalCode { get; set; }

    [MaxLength(MaxLengthValues.EmployerName)]
    public string EmployerName { get; set; } = string.Empty;
    [MaxLength(MaxLengthValues.EmployerEin)]
    public string? EmployerEin { get; set; }
    [MaxLength(MaxLengthValues.EmployerAddressLine1)]
    public string? EmployerAddressLine1 { get; set; }
    [MaxLength(MaxLengthValues.EmployerCityStateZip)]
    public string? EmployerCityStateZip { get; set; }

    public decimal? Box1Wages { get; set; }
    public decimal? Box2FederalTaxWithheld { get; set; }
    public decimal? Box3SocialSecurityWages { get; set; }
    public decimal? Box4SocialSecurityTaxWithheld { get; set; }
    public decimal? Box5MedicareWages { get; set; }
    public decimal? Box6MedicareTaxWithheld { get; set; }
    public decimal Box7SocialSecurityTips { get; set; }
    public decimal Box8AllocatedTips { get; set; }
    public decimal Box10DependentCareBenefits { get; set; }

    public List<StoredBox12Entry> Box12Entries { get; set; } = [];
    public bool IsStatutoryEmployee { get; set; }
    public bool HasRetirementPlan { get; set; }
    public bool HasThirdPartySickPay { get; set; }

}

[ModelIgnore]
public class StoredBox12Entry
{
    public readonly struct MaxLengthValues
    {
        public const int Code = 2;
    }

    [MaxLength(MaxLengthValues.Code)]
    public string Code { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
