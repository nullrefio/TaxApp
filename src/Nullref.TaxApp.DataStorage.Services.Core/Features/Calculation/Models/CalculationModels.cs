using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using NodaTime;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Calculation.Models;

[ReadOnly(true)]
public class CalculationLineModel : AbstractValidatableModel, IModel
{
    [Required]
    public string LineId { get; internal set; } = string.Empty;

    [Required]
    public TaxFormConstants Form { get; internal set; }

    [Required]
    public string Label { get; internal set; } = string.Empty;

    [Required]
    public decimal Amount { get; internal set; }

    /// <summary>The "how was this computed" text for the review screen.</summary>
    [Required]
    public string Explanation { get; internal set; } = string.Empty;
}

[ReadOnly(true)]
public class CalculationModel : AbstractValidatableModel, IModel
{
    [Required]
    public Guid CalculationId { get; internal set; }

    [Required]
    [LocalDateTimeRange]
    public LocalDateTime CalculatedTimestamp { get; internal set; }

    [Required]
    public string RulesVersion { get; internal set; } = string.Empty;

    /// <summary>True when the return's inputs have changed since this was calculated; calculate again before printing.</summary>
    [Required]
    public bool IsStale { get; internal set; }

    [Required]
    public decimal RefundAmount { get; internal set; }

    [Required]
    public decimal AmountOwed { get; internal set; }

    [Required]
    public List<CalculationLineModel> Lines { get; internal set; } = [];
}
