using System.Globalization;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace Nullref.TaxApp.Forms.W2Import;

public interface IW2Parser
{
    /// <summary>Reads the first page of a W-2 PDF that has a text layer. Throws <see cref="W2ParseException"/> for anything else.</summary>
    ParsedW2 Parse(Stream pdf);
}

/// <summary>
/// Reads a W-2 from its text layer by position: it finds each box's printed label ("1  Wages, tips, other compensation") and reads the
/// text inside that box, rather than trusting the order the producer wrote the text in. Only page 1 is read; later pages are duplicate
/// copies for state filing. Scanned or photographed W-2s have no text layer and are refused.
/// </summary>
/// <remarks>
/// Written against the layout of the mock W-2s in <c>mock-returns/</c>, which follows the IRS form. Real payroll providers vary, which is why
/// the result is always shown to the person to confirm before anything is saved. Nothing here logs or stores the document or its values.
/// </remarks>
public sealed class W2PdfParser : IW2Parser
{
    private const int MinimumLabelsFound = 8;
    private const double LineTolerance = 2.5;

    private static readonly (string Key, Regex Pattern)[] Labels =
    [
        ("a", Rx(@"^a\s+Employee.?s social security number")),
        ("b", Rx(@"^b\s+Employer identification number")),
        ("c", Rx(@"^c\s+Employer.?s name")),
        ("d", Rx(@"^d\s+Control number")),
        ("e", Rx(@"^e\s+Employee.?s first name")),
        ("f", Rx(@"^f\s+Employee.?s address")),
        ("1", Rx(@"^1\s+Wages")),
        ("2", Rx(@"^2\s+Federal income tax")),
        ("3", Rx(@"^3\s+Social security wages")),
        ("4", Rx(@"^4\s+Social security tax")),
        ("5", Rx(@"^5\s+Medicare wages")),
        ("6", Rx(@"^6\s+Medicare tax")),
        ("7", Rx(@"^7\s+Social security tips")),
        ("8", Rx(@"^8\s+Allocated tips")),
        ("9", Rx(@"^9$")), // not read; marks where box 7's cell ends
        ("10", Rx(@"^10\s+Dependent care")),
        ("11", Rx(@"^11\s+Nonqualified")),
        ("12a", Rx(@"^12a\b")),
        ("12b", Rx(@"^12b\b")),
        ("12c", Rx(@"^12c\b")),
        ("12d", Rx(@"^12d\b")),
        ("13", Rx(@"^13$")),
        ("14", Rx(@"^14\s+Other")),
        // Boxes 15 to 20 are not read; their labels only mark where the boxes above end.
        ("15", Rx(@"^15\s+State")),
        ("16", Rx(@"^16\s+State wages")),
        ("17", Rx(@"^17\s+State income")),
        ("18", Rx(@"^18\s+Local wages")),
        ("19", Rx(@"^19\s+Local income")),
        ("20", Rx(@"^20\s+Locality")),
    ];

    private static readonly Regex SsnPattern = Rx(@"(\d{3})[-\s]?(\d{2})[-\s]?(\d{4})");
    private static readonly Regex MaskedSsnPattern = Rx(@"[X*•]{3}[-\s]?[X*•]{2}[-\s]?(\d{4})");
    private static readonly Regex EinPattern = Rx(@"(\d{2})-?(\d{7})");
    private static readonly Regex CityStateZip = Rx(@"^(?<city>.*?),?\s+(?<state>[A-Za-z]{2})\s+(?<zip>\d{5}(?:-\d{4})?)$");
    private static readonly Regex Box12Line = Rx(@"^(?<code>[A-Za-z]{1,2})\s+\$?(?<amount>[\d,]+(?:\.\d{1,2})?)$");

    public ParsedW2 Parse(Stream pdf)
    {
        ArgumentNullException.ThrowIfNull(pdf);

        Page page;
        PdfDocument document;
        try
        {
            document = PdfDocument.Open(pdf);
            page = document.GetPage(1);
        }
        catch (Exception e) when (e is not W2ParseException)
        {
            throw new W2ParseException("We could not open that PDF. Check that it is a complete, unprotected W-2.", e);
        }

        using (document)
        {
            var items = page.GetWords()
                .Select(w => new Item(w.Text, w.BoundingBox.Left, w.BoundingBox.Right, w.BoundingBox.Top, w.BoundingBox.Bottom))
                .ToList();

            if (items.Count == 0)
                throw new W2ParseException("That PDF has no readable text, so it looks like a scan or a photo. Upload the PDF your employer or payroll provider gave you, or enter your W-2 by hand.");

            var anchors = FindAnchors(items);
            var missingLabels = new[] { "1", "c", "a" }.Where(k => !anchors.ContainsKey(k)).ToList();
            if (anchors.Count < MinimumLabelsFound || missingLabels.Count > 0)
                throw new W2ParseException("That PDF does not look like a W-2 we can read. Enter your W-2 by hand instead.");

            return Read(items, anchors, page);
        }
    }

    private static ParsedW2 Read(List<Item> items, Dictionary<string, Item> anchors, Page page)
    {
        var warnings = new List<string>();
        var pageRight = page.Width;

        List<string> Lines(string key) => RegionLines(items, anchors, key, pageRight);

        // Identity
        var ssnText = string.Join(' ', Lines("a"));
        string? ssn = null, ssnLast4 = null;
        if (SsnPattern.Match(ssnText) is { Success: true } ssnMatch)
        {
            ssn = ssnMatch.Groups[1].Value + ssnMatch.Groups[2].Value + ssnMatch.Groups[3].Value;
            ssnLast4 = ssnMatch.Groups[3].Value;
        }
        else if (MaskedSsnPattern.Match(ssnText) is { Success: true } masked)
        {
            ssnLast4 = masked.Groups[1].Value;
        }
        else
        {
            warnings.Add("We could not read the Social Security number.");
        }

        var einText = string.Join(' ', Lines("b"));
        var ein = EinPattern.Match(einText) is { Success: true } einMatch ? $"{einMatch.Groups[1].Value}-{einMatch.Groups[2].Value}" : null;
        if (ein is null) warnings.Add("We could not read the employer's EIN.");

        var employerLines = Lines("c");
        var employerName = employerLines.FirstOrDefault() ?? string.Empty;
        if (employerName.Length == 0) warnings.Add("We could not read the employer's name.");

        var (firstName, middleInitial, lastName) = ReadName(items, anchors, pageRight, warnings);

        var addressLines = Lines("f");
        if (addressLines.Count == 0) addressLines = Lines("e").Skip(1).ToList(); // some payroll forms print the address under the name
        ReadAddress(addressLines, out var line1, out var city, out var state, out var zip);

        // Money boxes
        decimal? Money(string key, string name)
        {
            var text = Lines(key).FirstOrDefault();
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (TryParseMoney(text, out var value)) return value;
            warnings.Add($"We could not read {name}.");
            return null;
        }

        var box1 = Money("1", "box 1 (wages)");
        var box2 = Money("2", "box 2 (federal tax withheld)");
        var box3 = Money("3", "box 3 (Social Security wages)");
        var box4 = Money("4", "box 4 (Social Security tax)");
        var box5 = Money("5", "box 5 (Medicare wages)");
        var box6 = Money("6", "box 6 (Medicare tax)");
        if (box1 is null) warnings.Add("Box 1 is empty or unreadable.");

        // Box 12
        var box12 = new List<ParsedBox12Entry>();
        foreach (var key in new[] { "12a", "12b", "12c", "12d" })
        {
            foreach (var line in Lines(key))
            {
                if (Box12Line.Match(line) is { Success: true } m && TryParseMoney(m.Groups["amount"].Value, out var amount))
                    box12.Add(new ParsedBox12Entry { Code = m.Groups["code"].Value.ToUpperInvariant(), Amount = amount });
                else
                    warnings.Add($"We could not read box {key} (\"{line}\").");
            }
        }

        var (statutory, retirement, sickPay) = ReadBox13(items, anchors, pageRight);

        AddSanityWarnings(warnings, box1, box2, box3, box4, box5, box6);

        return new ParsedW2
        {
            TaxYear = ReadTaxYear(items, page),
            Employee = new ParsedW2Employee
            {
                FirstName = firstName, MiddleInitial = middleInitial, LastName = lastName,
                Ssn = ssn, SsnLast4 = ssnLast4,
                AddressLine1 = line1, City = city, State = state, PostalCode = zip,
            },
            Employer = new ParsedW2Employer
            {
                Name = employerName, Ein = ein,
                AddressLine1 = employerLines.Count > 1 ? employerLines[1] : null,
                CityStateZip = employerLines.Count > 2 ? employerLines[^1] : null,
            },
            Box1Wages = box1, Box2FederalTaxWithheld = box2, Box3SocialSecurityWages = box3,
            Box4SocialSecurityTaxWithheld = box4, Box5MedicareWages = box5, Box6MedicareTaxWithheld = box6,
            Box7SocialSecurityTips = Money("7", "box 7") ?? 0m,
            Box8AllocatedTips = Money("8", "box 8") ?? 0m,
            Box10DependentCareBenefits = Money("10", "box 10") ?? 0m,
            Box12Entries = box12,
            IsStatutoryEmployee = statutory, HasRetirementPlan = retirement, HasThirdPartySickPay = sickPay,
            Warnings = warnings,
        };
    }

    private static void AddSanityWarnings(List<string> warnings, decimal? b1, decimal? b2, decimal? b3, decimal? b4, decimal? b5, decimal? b6)
    {
        if (b1 is not null && b2 is not null && b2 > b1)
            warnings.Add("Box 2 (federal tax withheld) is larger than box 1 (wages). Check the amounts.");
        if (b3 is > 0 && b4 is not null && Math.Abs((b3.Value * 0.062m) - b4.Value) > b3.Value * 0.005m + 1m)
            warnings.Add("Box 4 is not close to 6.2% of box 3. Check the amounts.");
        if (b5 is > 0 && b6 is not null && Math.Abs((b5.Value * 0.0145m) - b6.Value) > b5.Value * 0.003m + 1m)
            warnings.Add("Box 6 is not close to 1.45% of box 5. Check the amounts.");
    }

    // ---------------------------------------------------------------- layout

    private sealed record Item(string Text, double Left, double Right, double Top, double Bottom)
    {
        public double Height => Top - Bottom;
        public double MidY => (Top + Bottom) / 2;
        public double MidX => (Left + Right) / 2;
    }

    /// <summary>Joins neighbouring words on one line into phrases, so a printed label becomes one item.</summary>
    private static List<Item> Phrases(IEnumerable<Item> words)
    {
        var result = new List<Item>();
        foreach (var line in GroupLines(words))
        {
            Item? current = null;
            foreach (var word in line.OrderBy(w => w.Left))
            {
                if (current is not null && word.Left - current.Right < 1.2 * Math.Max(current.Height, word.Height))
                    current = new Item($"{current.Text} {word.Text}", current.Left, word.Right,
                        Math.Max(current.Top, word.Top), Math.Min(current.Bottom, word.Bottom));
                else
                {
                    if (current is not null) result.Add(current);
                    current = word;
                }
            }
            if (current is not null) result.Add(current);
        }
        return result;
    }

    /// <summary>Lines of words, top of the page first.</summary>
    private static List<List<Item>> GroupLines(IEnumerable<Item> words)
    {
        var lines = new List<(double Y, List<Item> Words)>();
        foreach (var word in words.OrderByDescending(w => w.MidY))
        {
            var index = lines.FindIndex(l => Math.Abs(l.Y - word.MidY) <= LineTolerance);
            if (index < 0) lines.Add((word.MidY, [word]));
            else lines[index].Words.Add(word);
        }
        return lines.OrderByDescending(l => l.Y).Select(l => l.Words).ToList();
    }

    private static Dictionary<string, Item> FindAnchors(List<Item> items)
    {
        var anchors = new Dictionary<string, Item>();
        // Reading order, so the first label found wins when a phrase appears twice.
        foreach (var phrase in Phrases(items).OrderByDescending(p => Math.Round(p.Top)).ThenBy(p => p.Left))
        {
            foreach (var (key, pattern) in Labels)
            {
                if (!anchors.ContainsKey(key) && pattern.IsMatch(phrase.Text))
                {
                    anchors[key] = phrase;
                    break;
                }
            }
        }
        return anchors;
    }

    /// <summary>The box's cell: from its label's left edge to the next label on the same row, down to the next label below it.</summary>
    private static (double Left, double Right, double Top, double Bottom) Region(
        Dictionary<string, Item> anchors, string key, double pageRight)
    {
        var anchor = anchors[key];
        var left = anchor.Left - 4;

        var sameRowToRight = anchors.Values
            .Where(o => !ReferenceEquals(o, anchor) && Math.Abs(o.Top - anchor.Top) <= 4 && o.Left > anchor.Right)
            .Select(o => o.Left)
            .DefaultIfEmpty(pageRight)
            .Min();
        var right = sameRowToRight >= pageRight ? pageRight : sameRowToRight - 1;

        var below = anchors.Values
            .Where(o => !ReferenceEquals(o, anchor) && o.Top < anchor.Bottom - 1 && o.Left >= left && o.Left < right)
            .Select(o => o.Top)
            .DefaultIfEmpty(0)
            .Max();

        return (left, right, anchor.Bottom + 0.5, below - 0.5);
    }

    private static List<string> RegionLines(List<Item> items, Dictionary<string, Item> anchors, string key, double pageRight)
    {
        if (!anchors.ContainsKey(key)) return [];
        var (left, right, top, bottom) = Region(anchors, key, pageRight);
        var inside = items.Where(w => w.MidX >= left && w.MidX < right && w.Top <= top && w.Bottom >= bottom).ToList();
        return GroupLines(inside)
            .Select(line => string.Join(' ', line.OrderBy(w => w.Left).Select(w => w.Text)))
            .Where(text => text.Length > 0)
            .ToList();
    }

    private static (string First, string? Middle, string Last) ReadName(
        List<Item> items, Dictionary<string, Item> anchors, double pageRight, List<string> warnings)
    {
        if (!anchors.ContainsKey("e"))
            return (string.Empty, null, string.Empty);

        var (left, right, top, bottom) = Region(anchors, "e", pageRight);
        var inside = items.Where(w => w.MidX >= left && w.MidX < right && w.Top <= top && w.Bottom >= bottom).ToList();
        var firstLine = GroupLines(inside).FirstOrDefault();
        if (firstLine is null)
        {
            warnings.Add("We could not read the employee's name.");
            return (string.Empty, null, string.Empty);
        }

        // The form has a first-name column and a last-name column, so the two usually arrive as separate phrases.
        var phrases = Phrases(firstLine).OrderBy(p => p.Left).Select(p => p.Text).ToList();
        string given, last;
        if (phrases.Count >= 2)
        {
            given = phrases[0];
            last = phrases[1];
        }
        else
        {
            var tokens = phrases[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            last = tokens.Length > 1 ? tokens[^1] : string.Empty;
            given = string.Join(' ', tokens.Take(Math.Max(1, tokens.Length - 1)));
        }

        var givenTokens = given.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string? middle = null;
        if (givenTokens.Length > 1 && givenTokens[^1].TrimEnd('.').Length == 1)
        {
            middle = givenTokens[^1].TrimEnd('.');
            givenTokens = givenTokens[..^1];
        }

        var first = string.Join(' ', givenTokens);
        if (first.Length == 0 || last.Length == 0) warnings.Add("We could not read the employee's full name.");
        return (first, middle, last);
    }

    private static void ReadAddress(List<string> lines, out string? line1, out string? city, out string? state, out string? zip)
    {
        line1 = city = state = zip = null;
        if (lines.Count == 0) return;
        line1 = lines.Count > 1 ? lines[0] : null;
        var last = lines[^1];
        if (CityStateZip.Match(last) is { Success: true } m)
        {
            city = m.Groups["city"].Value.Trim();
            state = m.Groups["state"].Value.ToUpperInvariant();
            zip = m.Groups["zip"].Value;
        }
        else
        {
            line1 ??= last;
        }
    }

    /// <summary>Box 13's three tick boxes. A mark counts for the label nearest to its right.</summary>
    private static (bool Statutory, bool Retirement, bool SickPay) ReadBox13(
        List<Item> items, Dictionary<string, Item> anchors, double pageRight)
    {
        if (!anchors.ContainsKey("13")) return (false, false, false);

        var (left, right, top, bottom) = Region(anchors, "13", pageRight);
        var inside = items.Where(w => w.MidX >= left && w.MidX < right && w.Top <= top && w.Bottom >= bottom).ToList();
        var marks = inside.Where(w => w.Text is "X" or "x" or "✓" or "✔").ToList();
        var names = inside
            .Where(w => w.Text.StartsWith("Statutory", StringComparison.OrdinalIgnoreCase)
                        || w.Text.StartsWith("Retirement", StringComparison.OrdinalIgnoreCase)
                        || w.Text.StartsWith("Third", StringComparison.OrdinalIgnoreCase))
            .ToList();

        bool Ticked(string prefix)
        {
            var label = names.FirstOrDefault(n => n.Text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            if (label is null) return false;
            var candidates = marks.Where(m => m.Right <= label.Left + 1 && Math.Abs(m.MidY - label.MidY) < 8).ToList();
            if (candidates.Count == 0) return false;
            var nearest = candidates.OrderBy(m => label.Left - m.Right).First();
            // The mark belongs to this label only if no other label is closer to it.
            return names.Where(n => n != label && n.Left >= nearest.Right - 1).All(n => n.Left - nearest.Right > label.Left - nearest.Right);
        }

        return (Ticked("Statutory"), Ticked("Retirement"), Ticked("Third"));
    }

    private static int? ReadTaxYear(List<Item> items, Page page)
    {
        // The year is printed large beside "Wage and Tax Statement"; other four-digit numbers on the page are smaller.
        var year = items
            .Where(w => Regex.IsMatch(w.Text, @"^20\d\d$"))
            .OrderByDescending(w => w.Height)
            .Select(w => int.Parse(w.Text, CultureInfo.InvariantCulture))
            .FirstOrDefault();
        if (year != 0) return year;

        var match = Regex.Match(page.Text, @"W-2\s*\(?(20\d\d)\)?");
        return match.Success ? int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) : null;
    }

    private static bool TryParseMoney(string text, out decimal value)
    {
        var cleaned = text.Replace("$", string.Empty).Replace(",", string.Empty).Replace(" ", string.Empty).Trim();
        var negative = cleaned.StartsWith('(') && cleaned.EndsWith(')');
        cleaned = cleaned.Trim('(', ')');
        if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
        {
            if (negative) value = -value;
            return true;
        }
        return false;
    }

    private static Regex Rx(string pattern) => new(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
