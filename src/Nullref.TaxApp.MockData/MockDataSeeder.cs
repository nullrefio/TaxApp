namespace Nullref.TaxApp.MockData;

/// <summary>
/// Builds the demo dataset: demo accounts that share one documented password, each with a saved
/// return (single, married filing jointly, head of household) and its W-2s, so a freshly seeded
/// database never drops a demo user onto an empty dashboard.
/// </summary>
/// <remarks>
/// <para>
/// <b>All mock data lives in this project only.</b> Nothing outside here should generate or
/// depend on synthetic rows.
/// </para>
/// <para>
/// Everything is driven by one seeded mulberry32 generator, so a reseeded database holds the same
/// names, amounts and SSNs every time (ids and timestamps aside).
/// </para>
/// <para>
/// <b>Seeded SSNs start with 9.</b> The IRS never issues an SSN beginning with 9 (those are ITIN
/// territory), so a seeded number can never be a real person's.
/// </para>
/// </remarks>
public static class MockDataSeeder
{
    public const string DemoPassword = "DemoPassword-123";
    public const string DemoEmailDomain = "example.com";
    public const int DefaultAccountCount = 12;
    public const int SmallTestAccountCount = 3;
    public const int SeedTaxYear = 2025;

    /// <summary>
    /// Throwaway data-protection key used only to encrypt seeded SSNs / bank numbers. Not a secret:
    /// it is checked in on purpose, and a real environment never uses it. The API must be run with
    /// the same key id and key (see AGENTS.md) for seeded returns to decrypt.
    /// </summary>
    public const string DemoKeyId = "demo";
    public static readonly string DemoKeyBase64 = Convert.ToBase64String(
        System.Text.Encoding.UTF8.GetBytes("demo-key-not-a-secret-32-bytes!!"));

    private const int RandomSeed = 20251101;

    private static readonly string[] FirstNames =
        ["Avery", "Jordan", "Riley", "Casey", "Morgan", "Taylor", "Quinn", "Rowan", "Harper", "Emerson", "Dakota", "Sage"];

    private static readonly string[] LastNames =
        ["Alvarez", "Brennan", "Chen", "Dubois", "Eriksen", "Fofana", "Gupta", "Haddad", "Ito", "Jensen", "Kowalski", "Lindqvist"];

    private static readonly string[] Employers =
        ["Northwind Logistics", "Contoso Health", "Fabrikam Foods", "Tailspin Aerospace", "Adventure Works", "Litware Labs"];

    private static readonly (string City, UsStateConstants State, string Postal)[] Places =
    [
        ("Austin", UsStateConstants.TX, "78701"),
        ("Denver", UsStateConstants.CO, "80202"),
        ("Columbus", UsStateConstants.OH, "43215"),
        ("Tampa", UsStateConstants.FL, "33602"),
        ("Portland", UsStateConstants.OR, "97201"),
    ];

    public static void Seed(
        DataContext context,
        bool purgeData = true,
        ILogger? logger = null,
        bool smallTest = false)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.Database.EnsureCreated();

        var autoDetect = context.ChangeTracker.AutoDetectChangesEnabled;
        context.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            if (purgeData) Purge(context, logger);

            var protector = SecretProtector.FromSettings(new DataProtectionSettings
            {
                KeyId = DemoKeyId,
                Key = DemoKeyBase64
            });

            var count = smallTest ? SmallTestAccountCount : DefaultAccountCount;
            AddAccounts(context, protector, count, logger);
        }
        finally
        {
            context.ChangeTracker.AutoDetectChangesEnabled = autoDetect;
        }
    }

    /// <summary>Deletes every row, children first — ContextBase forces Restrict on every foreign key.</summary>
    private static void Purge(DataContext context, ILogger? logger)
    {
        logger?.LogInformation("Purging existing data...");
        context.ReturnCalculation.ExecuteDelete();
        context.W2Box12Entry.ExecuteDelete();
        context.W2.ExecuteDelete();
        context.Dependent.ExecuteDelete();
        context.Filer.ExecuteDelete();
        context.TaxReturn.ExecuteDelete();
        context.AccountToken.ExecuteDelete();
        context.UserAccount.ExecuteDelete();
        context.ChangeTracker.Clear();
    }

    private static void AddAccounts(DataContext context, SecretProtector protector, int count, ILogger? logger)
    {
        var random = new Mulberry32(RandomSeed);
        // One hash for every demo account: PBKDF2 at 210,000 iterations per account would make a reseed
        // slow for no benefit, and they all share the documented password anyway.
        var passwordHash = PasswordHasher.Hash(DemoPassword);

        for (var i = 1; i <= count; i++)
        {
            var account = new UserAccount
            {
                Email = $"demo{i}@{DemoEmailDomain}",
                PasswordHash = passwordHash,
                IsEmailVerified = true
            };
            context.UserAccount.Add(account);

            // Account 1 is deliberately empty: the first-day experience of a new user.
            if (i == 1) continue;

            var shape = (i - 2) % 3;
            AddReturn(context, protector, random, account, shape, i);
        }

        context.SaveChanges();
        logger?.LogInformation("Seeded {Count} accounts.", count);
    }

    private static void AddReturn(DataContext context, SecretProtector protector, Mulberry32 random, UserAccount account, int shape, int index)
    {
        var place = Places[random.Next(Places.Length)];
        var lastName = LastNames[random.Next(LastNames.Length)];

        var filingStatus = shape switch
        {
            0 => FilingStatusConstants.Single,
            1 => FilingStatusConstants.MarriedFilingJointly,
            _ => FilingStatusConstants.HeadOfHousehold
        };

        var taxReturn = new TaxReturn
        {
            UserAccountId = account.Id,
            TaxYear = SeedTaxYear,
            Status = index % 4 == 0 ? TaxReturnStatusConstants.Ready : TaxReturnStatusConstants.Draft,
            FilingStatus = filingStatus,
            AddressLine1 = $"{100 + random.Next(900)} Demo Street",
            City = place.City,
            State = place.State,
            PostalCode = place.Postal,
            RoutingNumberEncrypted = protector.Protect("110000000"),
            AccountNumberEncrypted = protector.Protect($"{random.Next(100000, 999999)}"),
            CharitableCashGifts = filingStatus == FilingStatusConstants.Single ? 0m : 250m
        };
        context.TaxReturn.Add(taxReturn);

        var primary = AddFiler(context, protector, random, taxReturn, FilerRoleConstants.Primary, lastName);
        AddW2(context, random, taxReturn, primary, withBox12: shape == 0);

        if (filingStatus == FilingStatusConstants.MarriedFilingJointly)
        {
            var spouse = AddFiler(context, protector, random, taxReturn, FilerRoleConstants.Spouse, lastName);
            AddW2(context, random, taxReturn, spouse, withBox12: false);
        }

        if (filingStatus != FilingStatusConstants.Single)
        {
            var ssn = NextSsn(random);
            context.Dependent.Add(new Dependent
            {
                TaxReturnId = taxReturn.Id,
                FirstName = FirstNames[random.Next(FirstNames.Length)],
                LastName = lastName,
                DateOfBirth = new DateTime(2016 + random.Next(6), 1 + random.Next(12), 1 + random.Next(28), 0, 0, 0, DateTimeKind.Utc),
                Relationship = DependentRelationshipConstants.Child,
                MonthsLivedWithFiler = 12,
                HasWorkValidSsn = true,
                SsnEncrypted = protector.Protect(ssn),
                SsnLast4 = ssn[^4..]
            });
        }
    }

    private static Filer AddFiler(DataContext context, SecretProtector protector, Mulberry32 random, TaxReturn taxReturn, FilerRoleConstants role, string lastName)
    {
        var ssn = NextSsn(random);
        var filer = new Filer
        {
            TaxReturnId = taxReturn.Id,
            Role = role,
            FirstName = FirstNames[random.Next(FirstNames.Length)],
            LastName = lastName,
            DateOfBirth = new DateTime(1970 + random.Next(30), 1 + random.Next(12), 1 + random.Next(28), 0, 0, 0, DateTimeKind.Utc),
            SsnEncrypted = protector.Protect(ssn),
            SsnLast4 = ssn[^4..],
            Occupation = "Analyst"
        };
        context.Filer.Add(filer);
        return filer;
    }

    private static void AddW2(DataContext context, Mulberry32 random, TaxReturn taxReturn, Filer filer, bool withBox12)
    {
        var wages = random.Next(30, 140) * 1000m + random.Next(0, 100);
        var w2 = new W2
        {
            TaxReturnId = taxReturn.Id,
            FilerId = filer.Id,
            EmployerName = Employers[random.Next(Employers.Length)],
            EmployerEin = $"9{random.Next(0, 10)}-{random.Next(1000000, 9999999)}",
            Box1Wages = wages,
            Box2FederalTaxWithheld = Math.Round(wages * 0.11m, 2),
            Box3SocialSecurityWages = wages,
            Box4SocialSecurityTaxWithheld = Math.Round(wages * 0.062m, 2),
            Box5MedicareWages = wages,
            Box6MedicareTaxWithheld = Math.Round(wages * 0.0145m, 2)
        };
        context.W2.Add(w2);

        if (withBox12)
        {
            context.W2Box12Entry.Add(new W2Box12Entry
            {
                W2Id = w2.Id,
                Code = Box12CodeConstants.W,
                Amount = 1200m
            });
        }
    }

    /// <summary>A syntactically valid SSN whose area number starts with 9 — never issued to a real person.</summary>
    private static string NextSsn(Mulberry32 random)
        => $"9{random.Next(10, 99)}-{random.Next(10, 99)}-{random.Next(1000, 9999)}".Replace("-", string.Empty);

    /// <summary>Small deterministic generator (mulberry32) so reseeds are reproducible.</summary>
    internal sealed class Mulberry32(int seed)
    {
        private uint _state = unchecked((uint)seed);

        public uint NextUInt()
        {
            unchecked
            {
                _state += 0x6D2B79F5;
                var z = _state;
                z = (z ^ (z >> 15)) * (z | 1);
                z ^= z + (z ^ (z >> 7)) * (z | 61);
                return z ^ (z >> 14);
            }
        }

        public int Next(int maxExclusive) => (int)(NextUInt() % (uint)maxExclusive);

        public int Next(int minInclusive, int maxExclusive) => minInclusive + Next(maxExclusive - minInclusive);
    }
}
