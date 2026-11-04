namespace Nullref.TaxApp.Domain.Types;

public enum FilingStatusConstants
{
    Unknown = 0,

    [Display(Name = "Single")]
    [Description("Unmarried on December 31 with no qualifying person for head of household")]
    Single = 1,

    [Display(Name = "Married filing jointly")]
    [Description("Married on December 31 and filing one return with your spouse")]
    MarriedFilingJointly = 2,

    [Display(Name = "Head of household")]
    [Description("Unmarried, paid more than half the cost of keeping up a home for a qualifying person")]
    HeadOfHousehold = 3,

    [Display(Name = "Qualifying surviving spouse")]
    [Description("Spouse died in one of the two previous years and you have a dependent child")]
    QualifyingSurvivingSpouse = 4,
}
