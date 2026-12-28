namespace Nullref.TaxApp.Forms;

/// <summary>
/// The non-calculated keys the field map must define for each form, next to the engine's line ids. Form 1040 gets the
/// full set; the schedules only repeat the names and the primary filer's SSN.
/// </summary>
public static class HeaderKeys
{
    public const string PrimaryFirstName = "Header.PrimaryFirstName";
    public const string PrimaryLastName = "Header.PrimaryLastName";
    public const string PrimarySsn = "Header.PrimarySsn";
    public const string SpouseFirstName = "Header.SpouseFirstName";
    public const string SpouseLastName = "Header.SpouseLastName";
    public const string SpouseSsn = "Header.SpouseSsn";
    public const string Street = "Header.Street";
    public const string Apartment = "Header.Apartment";
    public const string City = "Header.City";
    public const string State = "Header.State";
    public const string PostalCode = "Header.PostalCode";
    public const string NamesOnReturn = "Header.NamesOnReturn";

    public const string FilingStatusSingle = "Header.FilingStatus.Single";
    public const string FilingStatusJoint = "Header.FilingStatus.MarriedFilingJointly";
    public const string FilingStatusHeadOfHousehold = "Header.FilingStatus.HeadOfHousehold";
    public const string FilingStatusQualifyingSurvivingSpouse = "Header.FilingStatus.QualifyingSurvivingSpouse";

    /// <summary>The 1040 lists up to four dependents; the rest are not printed and the filer is told in the mailing instructions.</summary>
    public const int MaxDependentsPrinted = 4;

    public static string DependentFirstName(int n) => $"Header.Dependent{n}.FirstName";
    public static string DependentLastName(int n) => $"Header.Dependent{n}.LastName";
    public static string DependentLivedMoreThanHalfYear(int n) => $"Header.Dependent{n}.LivedMoreThanHalfYear";
    public static string DependentInUs(int n) => $"Header.Dependent{n}.InUs";
    public static string DependentStudent(int n) => $"Header.Dependent{n}.Student";
    public static string DependentDisabled(int n) => $"Header.Dependent{n}.Disabled";
    public static string DependentSsn(int n) => $"Header.Dependent{n}.Ssn";
    public static string DependentRelationship(int n) => $"Header.Dependent{n}.Relationship";
    public static string DependentChildTaxCredit(int n) => $"Header.Dependent{n}.ChildTaxCredit";
    public static string DependentOtherCredit(int n) => $"Header.Dependent{n}.OtherCredit";
}
