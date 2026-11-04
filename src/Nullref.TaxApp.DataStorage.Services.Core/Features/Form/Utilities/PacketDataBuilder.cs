using System.Globalization;
using Nullref.TaxApp.Forms;

namespace Nullref.TaxApp.DataStorage.Services.Core.Features.Form.Utilities;

/// <summary>A filer or dependent with the SSN already decrypted. Exists only while the packet is built.</summary>
internal sealed record PersonForPacket(string FirstName, string LastName, string Ssn);

internal sealed record DependentForPacket(PersonForPacket Person, DependentRelationshipConstants Relationship, bool QualifiesForChildTaxCredit);

/// <summary>Turns a saved return and its calculation lines into the values printed on each form. Pure: no database, no decryption.</summary>
internal static class PacketDataBuilder
{
    public static PacketData Build(
        DbEntity.TaxReturn taxReturn,
        IReadOnlyList<DbEntity.CalculationLine> lines,
        PersonForPacket primary,
        PersonForPacket? spouse,
        IReadOnlyList<DependentForPacket> dependents,
        decimal refund,
        decimal owed)
    {
        var data = new PacketData
        {
            TaxYear = taxReturn.TaxYear,
            Mailing = new MailingInfo(
                taxReturn.TaxYear,
                spouse is null ? Name(primary) : $"{Name(primary)} and {Name(spouse)}",
                taxReturn.State,
                refund,
                owed,
                spouse is not null),
        };

        var main = new FormValues();
        AddLines(main, lines, TaxFormConstants.Form1040);
        AddHeader(main, taxReturn, primary, spouse);
        AddDependents(main, dependents);
        data.Forms[TaxFormConstants.Form1040] = main;

        if (Total(lines, TaxFormConstants.Schedule1A) > 0)
            data.Forms[TaxFormConstants.Schedule1A] = ScheduleValues(lines, TaxFormConstants.Schedule1A, primary, spouse);

        if (Total(lines, TaxFormConstants.Schedule8812) > 0)
            data.Forms[TaxFormConstants.Schedule8812] = ScheduleValues(lines, TaxFormConstants.Schedule8812, primary, spouse);

        return data;
    }

    internal static string FormatAmount(decimal amount)
        => Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);

    internal static string FormatSsn(string digits)
        => digits.Length == 9 ? $"{digits[..3]}-{digits[3..5]}-{digits[5..]}" : digits;

    private static string Name(PersonForPacket person) => $"{person.FirstName} {person.LastName}".Trim();

    private static decimal Total(IReadOnlyList<DbEntity.CalculationLine> lines, TaxFormConstants form)
        => lines.Where(l => l.Form == form).Sum(l => Math.Abs(l.Amount));

    private static void AddLines(FormValues values, IReadOnlyList<DbEntity.CalculationLine> lines, TaxFormConstants form)
    {
        foreach (var line in lines.Where(l => l.Form == form))
            values.Text[line.LineId] = FormatAmount(line.Amount);
    }

    private static FormValues ScheduleValues(IReadOnlyList<DbEntity.CalculationLine> lines, TaxFormConstants form, PersonForPacket primary, PersonForPacket? spouse)
    {
        var values = new FormValues();
        AddLines(values, lines, form);
        values.Text[HeaderKeys.NamesOnReturn] = spouse is null ? Name(primary) : $"{Name(primary)} and {Name(spouse)}";
        values.Text[HeaderKeys.PrimarySsn] = FormatSsn(primary.Ssn);
        return values;
    }

    private static void AddHeader(FormValues values, DbEntity.TaxReturn taxReturn, PersonForPacket primary, PersonForPacket? spouse)
    {
        values.Text[HeaderKeys.PrimaryFirstName] = primary.FirstName;
        values.Text[HeaderKeys.PrimaryLastName] = primary.LastName;
        values.Text[HeaderKeys.PrimarySsn] = FormatSsn(primary.Ssn);

        if (spouse is not null)
        {
            values.Text[HeaderKeys.SpouseFirstName] = spouse.FirstName;
            values.Text[HeaderKeys.SpouseLastName] = spouse.LastName;
            values.Text[HeaderKeys.SpouseSsn] = FormatSsn(spouse.Ssn);
        }

        values.Text[HeaderKeys.Street] = taxReturn.AddressLine1;
        if (!string.IsNullOrWhiteSpace(taxReturn.AddressLine2))
            values.Text[HeaderKeys.Apartment] = taxReturn.AddressLine2!;
        values.Text[HeaderKeys.City] = taxReturn.City;
        values.Text[HeaderKeys.State] = taxReturn.State.ToString();
        values.Text[HeaderKeys.PostalCode] = taxReturn.PostalCode;

        values.Checked.Add(taxReturn.FilingStatus switch
        {
            FilingStatusConstants.Single => HeaderKeys.FilingStatusSingle,
            FilingStatusConstants.MarriedFilingJointly => HeaderKeys.FilingStatusJoint,
            FilingStatusConstants.HeadOfHousehold => HeaderKeys.FilingStatusHeadOfHousehold,
            FilingStatusConstants.QualifyingSurvivingSpouse => HeaderKeys.FilingStatusQualifyingSurvivingSpouse,
            _ => throw new InvalidOperationException("The filing status is not set."),
        });
    }

    private static void AddDependents(FormValues values, IReadOnlyList<DependentForPacket> dependents)
    {
        for (var i = 0; i < dependents.Count && i < HeaderKeys.MaxDependentsPrinted; i++)
        {
            var n = i + 1;
            var dependent = dependents[i];
            values.Text[HeaderKeys.DependentName(n)] = Name(dependent.Person);
            values.Text[HeaderKeys.DependentSsn(n)] = FormatSsn(dependent.Person.Ssn);
            values.Text[HeaderKeys.DependentRelationship(n)] = dependent.Relationship.ToString();
            values.Checked.Add(dependent.QualifiesForChildTaxCredit
                ? HeaderKeys.DependentChildTaxCredit(n)
                : HeaderKeys.DependentOtherCredit(n));
        }
    }
}
