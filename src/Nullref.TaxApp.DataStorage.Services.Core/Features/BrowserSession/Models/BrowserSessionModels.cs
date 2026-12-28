using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.BrowserSession.Models;

/// <summary>
/// Returned once, when a visitor's session is created. The token is the only copy: the database keeps just its hash, so it
/// cannot be looked up again. The website keeps it in the browser and sends it back in the <c>X-Browser-Session</c> header.
/// </summary>
[ReadOnly(true)]
public class BrowserSessionStartedModel : AbstractValidatableModel, IModel
{
    [Required]
    public string Token { get; internal set; } = string.Empty;

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ExpiresTimestamp { get; internal set; }
}

/// <summary>The answers to the pre-account questions. Yes/no answers are keyed by the website's question id.</summary>
public class BrowserSessionAnswersModel : AbstractValidatableModel, IModel
{
    [Required]
    public Dictionary<string, bool> YesNo { get; set; } = [];

    [Range(0, 4)]
    public int? JobCount { get; set; }
}

/// <summary>
/// A W-2 the visitor has checked on the replica page. There is deliberately no Social Security number here, not even the last
/// four digits: it is never sent to us, shown by us or saved by us.
/// </summary>
public class BrowserSessionW2CreateModel : AbstractValidatableModel, IModel
{
    public const decimal MaxMoney = 100_000_000m;
    public const int MaxBox12Entries = 8;

    [Range(2000, 2100)]
    public int? TaxYear { get; set; }

    [Required, AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployeeFirstName)]
    public string EmployeeFirstName { get; set; } = string.Empty;

    [AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployeeMiddleInitial)]
    public string? EmployeeMiddleInitial { get; set; }

    [Required, AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployeeLastName)]
    public string EmployeeLastName { get; set; } = string.Empty;

    [AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployeeAddressLine1)]
    public string? EmployeeAddressLine1 { get; set; }

    [AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployeeCity)]
    public string? EmployeeCity { get; set; }

    [AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployeeState)]
    public string? EmployeeState { get; set; }

    [AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployeePostalCode)]
    public string? EmployeePostalCode { get; set; }

    [Required, AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployerName)]
    public string EmployerName { get; set; } = string.Empty;

    [AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployerEin)]
    public string? EmployerEin { get; set; }

    [AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployerAddressLine1)]
    public string? EmployerAddressLine1 { get; set; }

    [AutoTrim, MaxLength(DbEntity.StoredW2.MaxLengthValues.EmployerCityStateZip)]
    public string? EmployerCityStateZip { get; set; }

    [Range(0, (double)MaxMoney)] public decimal? Box1Wages { get; set; }
    [Range(0, (double)MaxMoney)] public decimal? Box2FederalTaxWithheld { get; set; }
    [Range(0, (double)MaxMoney)] public decimal? Box3SocialSecurityWages { get; set; }
    [Range(0, (double)MaxMoney)] public decimal? Box4SocialSecurityTaxWithheld { get; set; }
    [Range(0, (double)MaxMoney)] public decimal? Box5MedicareWages { get; set; }
    [Range(0, (double)MaxMoney)] public decimal? Box6MedicareTaxWithheld { get; set; }

    [Required, Range(0, (double)MaxMoney)]
    public decimal Box7SocialSecurityTips { get; set; }

    [Required, Range(0, (double)MaxMoney)]
    public decimal Box8AllocatedTips { get; set; }

    [Required, Range(0, (double)MaxMoney)]
    public decimal Box10DependentCareBenefits { get; set; }

    [MaxLength(MaxBox12Entries)]
    public List<BrowserSessionBox12CreateModel> Box12Entries { get; set; } = [];

    [Required]
    public bool IsStatutoryEmployee { get; set; }

    [Required]
    public bool HasRetirementPlan { get; set; }

    [Required]
    public bool HasThirdPartySickPay { get; set; }
}

public class BrowserSessionBox12CreateModel : AbstractValidatableModel, IModel
{
    [Required, AutoTrim, MaxLength(DbEntity.StoredBox12Entry.MaxLengthValues.Code)]
    public string Code { get; set; } = string.Empty;

    [Required, Range(0, (double)BrowserSessionW2CreateModel.MaxMoney)]
    public decimal Amount { get; set; }
}

[ReadOnly(true)]
public class BrowserSessionW2Model : BrowserSessionW2CreateModel
{
    [Required]
    public Guid BrowserSessionW2Id { get; internal set; }
}

[ReadOnly(true)]
public class BrowserSessionModel : AbstractValidatableModel, IModel
{
    [Required]
    [LocalDateTimeRange]
    public LocalDateTime ExpiresTimestamp { get; internal set; }

    /// <summary>True once an account has taken the session over. A claimed session cannot be changed.</summary>
    [Required]
    public bool IsClaimed { get; internal set; }

    [Required]
    public BrowserSessionAnswersModel Answers { get; internal set; } = new();

    [Required]
    public List<BrowserSessionW2Model> W2List { get; internal set; } = [];
}
