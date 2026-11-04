namespace Nullref.TaxApp.Domain.Types;

public enum FilerRoleConstants
{
    Unknown = 0,

    [Display(Name = "Primary filer")]
    [Description("The person who owns the account and signs first")]
    Primary = 1,

    [Display(Name = "Spouse")]
    [Description("The spouse on a joint return")]
    Spouse = 2,
}
