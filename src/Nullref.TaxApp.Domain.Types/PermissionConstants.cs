namespace Nullref.TaxApp.Domain.Types;

public enum PermissionConstants
{
    Unknown = 0,

    [Display(Name = "View returns")]
    [Description("View the signed-in account's tax returns, calculations and tax-year figures")]
    ReturnView = 1,

    [Display(Name = "Edit returns")]
    [Description("Create, change and delete the signed-in account's tax returns and produce the PDF")]
    ReturnEdit = 2,

    [Display(Name = "Manage account")]
    [Description("View and delete the signed-in account")]
    AccountManage = 3,
}

public enum PermissionCategoryConstants
{
    Unknown = 0,
    Returns = 1,
    Account = 2,
}

public static class PermissionConstantsExtensions
{
    /// <summary>Every new permission needs a case here, otherwise it lands in the Unknown category (standards section 21).</summary>
    public static PermissionCategoryConstants GetCategoryForPermission(this PermissionConstants permission) => permission switch
    {
        PermissionConstants.ReturnView => PermissionCategoryConstants.Returns,
        PermissionConstants.ReturnEdit => PermissionCategoryConstants.Returns,
        PermissionConstants.AccountManage => PermissionCategoryConstants.Account,
        _ => PermissionCategoryConstants.Unknown,
    };
}
