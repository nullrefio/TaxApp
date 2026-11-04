namespace Nullref.TaxApp.Domain.Types;

/// <summary>
/// W-2 box 12 codes the app knows by name. Append only. Which of them a return may carry is rules data
/// (<c>box12.allowedCodes</c> in the year's rules file); a code that is not on that list stops the wizard
/// with GateReasonConstants.Box12CodeNotAllowed.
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

    [Display(Name = "C")]
    [Description("Taxable cost of group-term life insurance over $50,000 (informational)")]
    C = 8,

    [Display(Name = "D")]
    [Description("401(k) elective deferrals")]
    D = 9,

    [Display(Name = "E")]
    [Description("403(b) elective deferrals")]
    E = 10,

    [Display(Name = "F")]
    [Description("408(k)(6) SEP elective deferrals")]
    F = 11,

    [Display(Name = "G")]
    [Description("457(b) elective deferrals")]
    G = 12,

    [Display(Name = "S")]
    [Description("408(p) SIMPLE elective deferrals")]
    S = 13,

    [Display(Name = "J")]
    [Description("Nontaxable sick pay (informational)")]
    J = 14,

    [Display(Name = "P")]
    [Description("Moving expense reimbursement (informational)")]
    P = 15,

    [Display(Name = "V")]
    [Description("Income from exercise of nonstatutory stock options (informational)")]
    V = 16,

    [Display(Name = "Y")]
    [Description("Section 409A nonqualified deferred compensation deferrals (informational)")]
    Y = 17,

    [Display(Name = "AA")]
    [Description("Roth 401(k) contributions")]
    AA = 18,

    [Display(Name = "BB")]
    [Description("Roth 403(b) contributions")]
    BB = 19,

    [Display(Name = "DD")]
    [Description("Cost of employer-sponsored health coverage (informational)")]
    DD = 20,

    [Display(Name = "EE")]
    [Description("Roth 457(b) contributions")]
    EE = 21,
}
