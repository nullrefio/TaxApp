namespace Nullref.TaxApp.Domain.Types;

public enum TaxReturnStatusConstants
{
    Unknown = 0,

    [Display(Name = "Draft")]
    [Description("Still being filled in, or inputs changed since the last calculation")]
    Draft = 1,

    [Display(Name = "Ready")]
    [Description("Calculated and reviewed, ready to print")]
    Ready = 2,

    [Display(Name = "Printed")]
    [Description("A PDF packet has been generated")]
    Printed = 3,
}
