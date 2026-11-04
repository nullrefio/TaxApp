namespace Nullref.TaxApp.Domain.Types;

/// <summary>
/// W-2 box 12 codes the app knows by name. Append only: the allow-list of codes a return may carry is
/// still to be confirmed against the General Instructions for Forms W-2 and W-3 (iw2w3.pdf), and any
/// code the app does not list stops the wizard with GateReasonConstants.Box12CodeNotAllowed.
/// </summary>
public enum Box12CodeConstants
{
    Unknown = 0,

    [Display(Name = "A")]
    [Description("Uncollected Social Security or RRTA tax on tips (needs Schedule 2)")]
    A = 1,

    [Display(Name = "B")]
    [Description("Uncollected Medicare tax on tips (needs Schedule 2)")]
    B = 2,

    [Display(Name = "M")]
    [Description("Uncollected Social Security or RRTA tax on group-term life insurance (needs Schedule 2)")]
    M = 3,

    [Display(Name = "N")]
    [Description("Uncollected Medicare tax on group-term life insurance (needs Schedule 2)")]
    N = 4,

    [Display(Name = "W")]
    [Description("Employer contributions to a health savings account (needs Form 8889)")]
    W = 5,

    [Display(Name = "TP")]
    [Description("Qualified tips (Schedule 1-A tips deduction)")]
    TP = 6,

    [Display(Name = "TT")]
    [Description("Qualified overtime compensation (Schedule 1-A overtime deduction)")]
    TT = 7,
}
