namespace Nullref.TaxApp.Domain.Types;

/// <summary>High-deductible health plan coverage for one month, on the first day of the month. Append only.</summary>
public enum HsaCoverageConstants
{
    [Display(Name = "Not covered")]
    [Description("Not covered by a high-deductible health plan, or enrolled in Medicare")]
    None = 0,

    [Display(Name = "Self-only")]
    [Description("Self-only high-deductible health plan coverage")]
    SelfOnly = 1,

    [Display(Name = "Family")]
    [Description("Family high-deductible health plan coverage")]
    Family = 2,
}
