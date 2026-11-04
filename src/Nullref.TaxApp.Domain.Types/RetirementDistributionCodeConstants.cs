namespace Nullref.TaxApp.Domain.Types;

/// <summary>Form 1099-R box 7 distribution codes the app supports. Append only.</summary>
public enum RetirementDistributionCodeConstants
{
    Unknown = 0,

    [Display(Name = "Normal distribution (7)")]
    [Description("Box 7 code 7: taxable as shown in box 2a")]
    Normal = 1,

    [Display(Name = "Direct rollover (G)")]
    [Description("Box 7 code G: not taxable")]
    Rollover = 2,

    [Display(Name = "Early distribution, no exception (1)")]
    [Description("Box 7 code 1: taxable, plus the 10% additional tax")]
    EarlyNoException = 3,

    [Display(Name = "Early distribution, exception applies (2)")]
    [Description("Box 7 code 2: taxable, no additional tax")]
    EarlyWithException = 4,

    [Display(Name = "Disability (3)")]
    [Description("Box 7 code 3: taxable, no additional tax")]
    Disability = 5,

    [Display(Name = "Death (4)")]
    [Description("Box 7 code 4: taxable, no additional tax")]
    Death = 6,

    [Display(Name = "Qualified Roth distribution (Q)")]
    [Description("Box 7 code Q: not taxable")]
    QualifiedRoth = 7,
}
