namespace Nullref.TaxApp.Domain.Types;

/// <summary>
/// Relationship of a dependent to the filer. Append only. The list is a starting point and is to be
/// checked against Publication 501 and the Form 1040 instructions against the final 2025 forms.
/// </summary>
public enum DependentRelationshipConstants
{
    Unknown = 0,

    [Display(Name = "Son or daughter")]
    [Description("Biological or adopted child")]
    Child = 1,

    [Display(Name = "Stepchild")]
    [Description("Child of your spouse")]
    Stepchild = 2,

    [Display(Name = "Foster child")]
    [Description("Child placed with you by an authorized agency or court")]
    FosterChild = 3,

    [Display(Name = "Brother or sister")]
    [Description("Sibling, half sibling or step sibling")]
    Sibling = 4,

    [Display(Name = "Descendant of a child or sibling")]
    [Description("For example a grandchild, niece or nephew")]
    DescendantOfChildOrSibling = 5,

    [Display(Name = "Parent")]
    [Description("Parent or other direct ancestor")]
    Parent = 6,

    [Display(Name = "Other relative")]
    [Description("Any other relative who may qualify as a dependent")]
    OtherRelative = 7,
}
