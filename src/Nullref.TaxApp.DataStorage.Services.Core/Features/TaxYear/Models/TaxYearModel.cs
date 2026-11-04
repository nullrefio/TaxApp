using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.TaxYear.Models;

/// <summary>The year's headline figures, for the wizard's hints. Straight from the rules file.</summary>
[ReadOnly(true)]
public class TaxYearModel : AbstractValidatableModel, IModel
{
    [Required] public int TaxYear { get; internal set; }

    /// <summary>False while the rules are still checked against draft IRS forms.</summary>
    [Required] public bool IsFinal { get; internal set; }

    [Required] public decimal StandardDeductionSingle { get; internal set; }
    [Required] public decimal StandardDeductionMarriedFilingJointly { get; internal set; }
    [Required] public decimal StandardDeductionHeadOfHousehold { get; internal set; }
    [Required] public int SeniorAge { get; internal set; }
    [Required] public decimal CharitableCapSingle { get; internal set; }
    [Required] public decimal CharitableCapMarriedFilingJointly { get; internal set; }
    [Required] public decimal ChildTaxCreditPerChild { get; internal set; }
}
