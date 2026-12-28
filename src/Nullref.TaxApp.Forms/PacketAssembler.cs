using System.Globalization;
using System.Text.RegularExpressions;
using Nullref.TaxApp.TaxEngine.Printing;

namespace Nullref.TaxApp.Forms;

/// <summary>A filer or dependent with the SSN already decrypted. Exists only while the packet is built.</summary>
public sealed record PacketPerson(string FirstName, string LastName, string Ssn);

public sealed record PacketDependent(
    PacketPerson Person,
    DependentRelationshipConstants Relationship,
    bool QualifiesForChildTaxCredit,
    bool LivedWithFilerMoreThanHalfYear,
    bool IsFullTimeStudent,
    bool IsPermanentlyDisabled);

public sealed record PacketAddress(string Line1, string? Line2, string City, UsStateConstants State, string PostalCode);

/// <summary>
/// Combines the engine's printed form lines (<see cref="PrintedForm"/>) with the header facts only the database knows
/// (names, SSNs, address, dependents) into the values the packet builder fills in. Pure: no database, no decryption, no PDF.
/// </summary>
public static class PacketAssembler
{
    public static PacketData Assemble(
        int taxYear,
        FilingStatusConstants filingStatus,
        PacketAddress address,
        PacketPerson primary,
        PacketPerson? spouse,
        IReadOnlyList<PacketDependent> dependents,
        IReadOnlyList<PrintedForm> printed,
        decimal refund,
        decimal owed)
    {
        if (dependents.Count > HeaderKeys.MaxDependentsPrinted)
            throw new FormNotPrintableException(
                $"The return has {dependents.Count} dependents. Form 1040 lists four; the rest need an attached statement that cannot be printed yet.");

        var names = spouse is null ? Name(primary) : $"{Name(primary)} and {Name(spouse)}";
        var data = new PacketData
        {
            TaxYear = taxYear,
            Mailing = new MailingInfo(taxYear, names, address.State, refund, owed, spouse is not null),
        };

        foreach (var form in printed)
        {
            var values = new FormValues();
            foreach (var (key, text) in form.Text) values.Text[key] = text;
            foreach (var key in form.Checked) values.Checked.Add(key);

            if (form.Form == TaxFormConstants.Form1040)
            {
                AddHeader(values, filingStatus, address, primary, spouse);
                AddDependents(values, dependents);
            }
            else
            {
                if (form.Form == TaxFormConstants.ScheduleEic)
                    AddEicChildren(values, form, dependents);

                values.Text[HeaderKeys.NamesOnReturn] = names;
                var owner = form.Instance == nameof(FilerRoleConstants.Spouse) && spouse is not null ? spouse : primary;
                values.Text[HeaderKeys.PrimarySsn] = SsnDigits(owner.Ssn);
            }

            data.Add(form.Form, values, form.Instance);
        }

        if (data.Get(TaxFormConstants.Form1040) is null)
            throw new InvalidOperationException("The printed forms do not include Form 1040.");

        return data;
    }

    private static void AddEicChildren(FormValues values, PrintedForm form, IReadOnlyList<PacketDependent> dependents)
    {
        for (var column = 1; column <= form.DependentIndexes.Count; column++)
        {
            var index = form.DependentIndexes[column - 1];
            if (index >= dependents.Count)
                throw new InvalidOperationException("Schedule EIC refers to a dependent that is not on the return.");

            var child = dependents[index];
            values.Text[$"Child{column}.Name"] = Name(child.Person);
            values.Text[$"Child{column}.Ssn"] = SsnDigits(child.Person.Ssn);
            values.Text[$"Child{column}.Relationship"] = RelationshipText(child.Relationship);
        }
    }

    internal static string Name(PacketPerson person) => $"{person.FirstName} {person.LastName}".Trim();

    /// <summary>The SSN boxes on the IRS forms are nine-character comb fields: digits only, no dashes.</summary>
    internal static string SsnDigits(string ssn) => new(ssn.Where(char.IsDigit).ToArray());

    private static void AddHeader(FormValues values, FilingStatusConstants status, PacketAddress address, PacketPerson primary, PacketPerson? spouse)
    {
        values.Text[HeaderKeys.PrimaryFirstName] = primary.FirstName;
        values.Text[HeaderKeys.PrimaryLastName] = primary.LastName;
        values.Text[HeaderKeys.PrimarySsn] = SsnDigits(primary.Ssn);

        if (spouse is not null)
        {
            values.Text[HeaderKeys.SpouseFirstName] = spouse.FirstName;
            values.Text[HeaderKeys.SpouseLastName] = spouse.LastName;
            values.Text[HeaderKeys.SpouseSsn] = SsnDigits(spouse.Ssn);
        }

        values.Text[HeaderKeys.Street] = address.Line1;
        if (!string.IsNullOrWhiteSpace(address.Line2))
            values.Text[HeaderKeys.Apartment] = address.Line2!;
        values.Text[HeaderKeys.City] = address.City;
        values.Text[HeaderKeys.State] = address.State.ToString();
        values.Text[HeaderKeys.PostalCode] = address.PostalCode;

        values.Checked.Add(status switch
        {
            FilingStatusConstants.Single => HeaderKeys.FilingStatusSingle,
            FilingStatusConstants.MarriedFilingJointly => HeaderKeys.FilingStatusJoint,
            FilingStatusConstants.HeadOfHousehold => HeaderKeys.FilingStatusHeadOfHousehold,
            FilingStatusConstants.QualifyingSurvivingSpouse => HeaderKeys.FilingStatusQualifyingSurvivingSpouse,
            _ => throw new InvalidOperationException("The filing status is not set."),
        });
    }

    private static void AddDependents(FormValues values, IReadOnlyList<PacketDependent> dependents)
    {
        for (var i = 0; i < dependents.Count; i++)
        {
            var n = i + 1;
            var dependent = dependents[i];
            values.Text[HeaderKeys.DependentFirstName(n)] = dependent.Person.FirstName;
            values.Text[HeaderKeys.DependentLastName(n)] = dependent.Person.LastName;
            values.Text[HeaderKeys.DependentSsn(n)] = SsnDigits(dependent.Person.Ssn);
            values.Text[HeaderKeys.DependentRelationship(n)] = RelationshipText(dependent.Relationship);
            if (dependent.LivedWithFilerMoreThanHalfYear)
            {
                values.Checked.Add(HeaderKeys.DependentLivedMoreThanHalfYear(n));
                values.Checked.Add(HeaderKeys.DependentInUs(n));
            }

            if (dependent.IsFullTimeStudent) values.Checked.Add(HeaderKeys.DependentStudent(n));
            if (dependent.IsPermanentlyDisabled) values.Checked.Add(HeaderKeys.DependentDisabled(n));
            values.Checked.Add(dependent.QualifiesForChildTaxCredit
                ? HeaderKeys.DependentChildTaxCredit(n)
                : HeaderKeys.DependentOtherCredit(n));
        }
    }

    /// <summary>"FosterChild" prints as "Foster child".</summary>
    internal static string RelationshipText(DependentRelationshipConstants relationship)
    {
        var words = Regex.Replace(relationship.ToString(), "(?<=[a-z])(?=[A-Z])", " ").ToLower(CultureInfo.InvariantCulture);
        return char.ToUpper(words[0], CultureInfo.InvariantCulture) + words[1..];
    }

    public static string FormatAmount(decimal amount)
        => Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
}
