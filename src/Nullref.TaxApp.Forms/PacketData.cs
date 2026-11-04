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

/// <summary>The data for a whole packet: the forms to include, their values, and the mailing sheet.</summary>
public sealed class PacketData
{
    public int TaxYear { get; init; }
    public Dictionary<TaxFormConstants, FormValues> Forms { get; } = [];
    public required MailingInfo Mailing { get; init; }
}

public sealed record MailingInfo(
    int TaxYear,
    string FilerNames,
    UsStateConstants State,
    decimal RefundAmount,
    decimal AmountOwed,
    bool IsJoint);
