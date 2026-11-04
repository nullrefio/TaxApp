namespace Nullref.TaxApp.Domain.Types;

/// <summary>The income documents a return can carry besides W-2s. Append only.</summary>
public enum IncomeDocumentKindConstants
{
    Unknown = 0,

    [Display(Name = "Form 1099-INT")]
    [Description("Interest income")]
    Interest = 1,

    [Display(Name = "Form 1099-DIV")]
    [Description("Dividends and capital gain distributions")]
    Dividends = 2,

    [Display(Name = "Form SSA-1099")]
    [Description("Social Security benefits")]
    SocialSecurity = 3,

    [Display(Name = "Form 1099-R")]
    [Description("Pensions, annuities and IRA distributions")]
    Retirement = 4,

    [Display(Name = "Form 1099-G")]
    [Description("Unemployment compensation")]
    Unemployment = 5,
}
