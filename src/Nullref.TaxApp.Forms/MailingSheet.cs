using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Nullref.TaxApp.Forms;

/// <summary>
/// The last page of the packet. It is not sent to the IRS: it tells the filer where to mail the return, what to
/// sign and attach, the deadline, and how to pay a balance.
/// </summary>
internal static class MailingSheet
{
    public static void Render(PdfDocument document, MailingInfo info, WhereToFile whereToFile)
    {
        var page = document.AddPage();
        page.Size = PdfSharp.PageSize.Letter;

        using var graphics = XGraphics.FromPdfPage(page);
        var title = new XFont("taxapp", 18, XFontStyleEx.Bold);
        var heading = new XFont("taxapp", 12, XFontStyleEx.Bold);
        var body = new XFont("taxapp", 10.5, XFontStyleEx.Regular);

        double y = 56;
        const double left = 56;
        var width = page.Width.Point - left * 2;

        void Line(string text, XFont font, double gap = 16)
        {
            foreach (var wrapped in Wrap(graphics, text, font, width))
            {
                graphics.DrawString(wrapped, font, XBrushes.Black, new XPoint(left, y));
                y += gap;
            }
        }

        Line($"Mailing instructions - {info.TaxYear} Form 1040", title, 26);
        Line("This page is for you. Do not send it to the IRS.", body, 22);

        var result = info.AmountOwed > 0
            ? $"Amount you owe: {Dollars(info.AmountOwed)}"
            : info.RefundAmount > 0 ? $"Refund: {Dollars(info.RefundAmount)}" : "No refund and no balance due";
        Line($"Return for {info.FilerNames}. {result}.", heading, 24);

        Line("1. Sign and date", heading);
        Line(info.IsJoint
            ? "Both spouses sign and date Form 1040 in ink, where the form asks for it."
            : "Sign and date Form 1040 in ink, where the form asks for it.", body, 14);
        y += 8;

        Line("2. Attach", heading);
        Line("Attach Copy B of each W-2 to the front of Form 1040, and keep the schedules behind it in the order they are stacked here.", body, 14);
        y += 8;

        Line("3. Pay any balance", heading);
        Line(info.AmountOwed > 0
            ? "Pay through IRS Direct Pay at irs.gov/payments, or mail a check or money order payable to \"United States Treasury\" with Form 1040-V and write your SSN and \"" + info.TaxYear + " Form 1040\" on it."
            : "You do not owe a payment with this return.", body, 14);
        y += 8;

        Line("4. Mail it by April 15, " + (info.TaxYear + 1), heading);
        var center = whereToFile.Find(info.State);
        var address = center is null
            ? null
            : info.AmountOwed > 0 ? center.AddressWithPayment : center.AddressWithoutPayment;

        if (address is { Count: > 0 })
        {
            Line(info.AmountOwed > 0 ? "Mail to (payment enclosed):" : "Mail to (no payment enclosed):", body, 14);
            foreach (var addressLine in address)
                Line(addressLine, body, 14);
        }
        else
        {
            Line("Look up the address for your state on irs.gov (search \"Where to file Form 1040\"). Use the address for a return with a payment if you are enclosing a check, and the other address if you are not.", body, 14);
        }

        y += 8;
        Line("Paper returns take longer to process than e-filed returns. Keep a copy of everything you mail.", body, 14);
    }

    /// <summary>"$4,594". Fixed to US formatting so the server's culture cannot turn the dollar sign into a generic currency symbol.</summary>
    private static string Dollars(decimal amount)
        => "$" + Math.Round(amount, 0, MidpointRounding.AwayFromZero).ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("en-US"));

    private static IEnumerable<string> Wrap(XGraphics graphics, string text, XFont font, double width)
    {
        var line = string.Empty;
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = line.Length == 0 ? word : line + " " + word;
            if (graphics.MeasureString(candidate, font).Width > width && line.Length > 0)
            {
                yield return line;
                line = word;
            }
            else
            {
                line = candidate;
            }
        }

        if (line.Length > 0) yield return line;
    }
}
