namespace Nullref.TaxApp.Domain.Types;

/// <summary>The IRS forms the app fills in version 1. Append only.</summary>
public enum TaxFormConstants
{
    Unknown = 0,

    [Display(Name = "Form 1040")]
    [Description("U.S. Individual Income Tax Return")]
    Form1040 = 1,

    [Display(Name = "Schedule 1-A")]
    [Description("Additional deductions: tips, overtime, senior and new-vehicle loan interest")]
    Schedule1A = 2,

    [Display(Name = "Schedule 8812")]
    [Description("Credits for qualifying children and other dependents")]
    Schedule8812 = 3,

    [Display(Name = "Schedule 2")]
    [Description("Additional taxes")]
    Schedule2 = 4,

    [Display(Name = "Schedule 3")]
    [Description("Additional credits and payments")]
    Schedule3 = 5,

    [Display(Name = "Form 8959")]
    [Description("Additional Medicare Tax")]
    Form8959 = 6,

    [Display(Name = "Schedule 1")]
    [Description("Additional income and adjustments to income")]
    Schedule1 = 7,

    [Display(Name = "Form 8889")]
    [Description("Health savings accounts")]
    Form8889 = 8,

    [Display(Name = "Schedule B")]
    [Description("Interest and ordinary dividends")]
    ScheduleB = 9,

    [Display(Name = "Worksheet")]
    [Description("An IRS worksheet from the Form 1040 instructions or a publication")]
    Worksheet = 10,

    [Display(Name = "Form 8880")]
    [Description("Credit for qualified retirement savings contributions")]
    Form8880 = 11,

    [Display(Name = "Schedule EIC")]
    [Description("Earned income credit")]
    ScheduleEic = 12,

    [Display(Name = "Form 2441")]
    [Description("Child and dependent care expenses")]
    Form2441 = 13,

    [Display(Name = "Form 8863")]
    [Description("Education credits")]
    Form8863 = 14,

    [Display(Name = "Schedule D")]
    [Description("Capital gains and losses")]
    ScheduleD = 15,
}
