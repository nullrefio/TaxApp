namespace Nullref.TaxApp.Forms;

/// <summary>
/// Everything printed on one form, by key. Keys are the engine's line ids (for example <c>F1040.Wages</c>) and the
/// header keys the field map defines (<c>Header.PrimaryFirstName</c>). Text values are already formatted; a key in
/// <see cref="Checked"/> ticks its checkbox.
/// </summary>
public sealed class FormValues
{
    public Dictionary<string, string> Text { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Checked { get; } = new(StringComparer.Ordinal);
}

public sealed record PacketForm(TaxFormConstants Form, string Instance, FormValues Values);

/// <summary>The data for a whole packet: the forms to include, their values, and the mailing sheet.</summary>
public sealed class PacketData
{
    public int TaxYear { get; init; }
    public List<PacketForm> Forms { get; } = [];

    /// <summary>Adds one copy of a form. A return can need several copies of the same form (Form 8889 for each spouse); <paramref name="instance"/> tells them apart.</summary>
    public void Add(TaxFormConstants form, FormValues values, string instance = "") => Forms.Add(new PacketForm(form, instance, values));

    public FormValues? Get(TaxFormConstants form, string instance = "")
        => Forms.FirstOrDefault(f => f.Form == form && f.Instance == instance)?.Values;
    public required MailingInfo Mailing { get; init; }
}

public sealed record MailingInfo(
    int TaxYear,
    string FilerNames,
    UsStateConstants State,
    decimal RefundAmount,
    decimal AmountOwed,
    bool IsJoint);
