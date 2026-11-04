namespace Nullref.TaxApp.DataStorage.Entity;

/// <summary>
/// One line of the worksheet the review screen showed, stored in the jsonb <c>Lines</c> column of
/// <see cref="ReturnCalculation"/>. Mirrors the engine's <c>(form, line, amount, explanation)</c> tuple and its
/// stable line id such as <c>F1040.L15</c>.
/// </summary>
[ModelIgnore]
public class CalculationLine
{
    public readonly struct MaxLengthValues
    {
        public const int LineId = 50;
        public const int Line = 20;
        public const int Explanation = 2000;
    }

    [Required]
    [MaxLength(MaxLengthValues.LineId)]
    public string LineId { get; set; } = string.Empty;

    [Required]
    public TaxFormConstants Form { get; set; } = TaxFormConstants.Unknown;

    /// <summary>The printed line number, from the year's field map.</summary>
    [Required]
    [MaxLength(MaxLengthValues.Line)]
    public string Line { get; set; } = string.Empty;

    [Required]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(MaxLengthValues.Explanation)]
    public string Explanation { get; set; } = string.Empty;
}
