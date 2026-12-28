namespace Nullref.TaxApp.MockData;

/// <summary>
/// Builds the demo dataset: demo accounts that share one documented password, each holding a saved return with its
/// W-2s, so a freshly seeded database never drops a demo user onto an empty dashboard.
/// </summary>
/// <remarks>
/// <para>
/// <b>All mock data lives in this project and in <c>mock-returns/</c>.</b> Nothing outside should generate or depend on
/// synthetic rows.
/// </para>
/// <para>
/// The people, jobs, employers and W-2 amounts come from <c>mock-returns/personas.json</c> and <c>manifest.json</c>
/// (embedded here, see <see cref="MockPersonas"/>), the same files that describe the mock W-2 PDFs. A seeded return therefore matches the
/// PDF a demo user would upload for the same tax year: same names, SSNs, employer and boxes 1 to 6.
/// </para>
/// <para>
/// <b>Seeded SSNs start with 9.</b> The IRS never issues an SSN beginning with 9 (those are ITIN
/// territory), so a seeded number can never be a real person's.
/// </para>
/// <para>
/// Box 12 codes the app has no entry for (D, DD and so on) are informational and are not stored, exactly as a user
/// would leave them out of the W-2 step.
/// </para>
/// </remarks>
public static class MockDataSeeder
{
    public const string DemoPassword = "DemoPassword-123";
    public const string DemoEmailDomain = "example.com";
    public const int DefaultAccountCount = 12;
    public const int SmallTestAccountCount = 3;

    /// <summary>The tax year the seeded returns are for. Only years the rules provider knows can be opened.</summary>
    public const int SeedTaxYear = 2025;

    /// <summary>
    /// Throwaway data-protection key used only to encrypt seeded SSNs / bank numbers. Not a secret:
    /// it is checked in on purpose, and a real environment never uses it. The API must be run with
    /// the same key id and key (see AGENTS.md) for seeded returns to decrypt.
    /// </summary>
    public const string DemoKeyId = "demo";
    public static readonly string DemoKeyBase64 = Convert.ToBase64String(
        System.Text.Encoding.UTF8.GetBytes("demo-key-not-a-secret-32-bytes!!"));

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
            AddAccounts(context, protector, MockPersonas.Load(), count, logger);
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
        context.IncomeDocument.ExecuteDelete();
        context.W2Box12Entry.ExecuteDelete();
        context.W2.ExecuteDelete();
        context.Dependent.ExecuteDelete();
        context.Filer.ExecuteDelete();
        context.TaxReturn.ExecuteDelete();
        context.BrowserSessionW2.ExecuteDelete();
        context.BrowserSession.ExecuteDelete();
        context.AccountToken.ExecuteDelete();
        context.UserAccount.ExecuteDelete();
        context.ChangeTracker.Clear();
    }

    private static void AddAccounts(DataContext context, SecretProtector protector, MockPersonas personas, int count, ILogger? logger)
    {
        // One hash for every demo account: PBKDF2 at 210,000 iterations per account would make a reseed
        // slow for no benefit, and they all share the documented password anyway.
        var passwordHash = PasswordHasher.Hash(DemoPassword);

        for (var i = 1; i <= count; i++)
        {
            var email = $"demo{i}@{DemoEmailDomain}";
            var account = new UserAccount
            {
                Email = email,
                PasswordHash = passwordHash,
                IsEmailVerified = true
            };
            context.UserAccount.Add(account);

            // Account 1 is deliberately empty: the first-day experience of a new user.
            if (i == 1) continue;

            var people = personas.PeopleFor(email);
            if (people.Count == 0)
            {
                logger?.LogWarning("No persona for {Email}; seeded it without a return.", email);
                continue;
            }

            AddReturn(context, protector, personas, account, people, i);
        }

        context.SaveChanges();
        logger?.LogInformation("Seeded {Count} accounts.", count);
    }

    private static void AddReturn(
        DataContext context,
        SecretProtector protector,
        MockPersonas personas,
        UserAccount account,
        IReadOnlyList<MockPerson> people,
        int index)
    {
        var primaryPerson = people[0];
        var filingStatus = primaryPerson.FilingStatus switch
        {
            "single" => FilingStatusConstants.Single,
            "mfj" => FilingStatusConstants.MarriedFilingJointly,
            "hoh" => FilingStatusConstants.HeadOfHousehold,
            var other => throw new InvalidOperationException($"Unknown filing status '{other}' for {primaryPerson.Email}.")
        };

        var taxReturn = new TaxReturn
        {
            UserAccountId = account.Id,
            TaxYear = SeedTaxYear,
            Status = index % 4 == 0 ? TaxReturnStatusConstants.Ready : TaxReturnStatusConstants.Draft,
            FilingStatus = filingStatus,
            AddressLine1 = primaryPerson.AddressLine1,
            City = primaryPerson.City,
            State = Enum.Parse<UsStateConstants>(primaryPerson.State),
            PostalCode = primaryPerson.PostalCode,
            // Not a real bank: the routing number is an obviously invalid sample and the account number is derived from the demo index.
            RoutingNumberEncrypted = protector.Protect("110000000"),
            AccountNumberEncrypted = protector.Protect($"{100000 + index * 7919}"),
            CharitableCashGifts = filingStatus == FilingStatusConstants.Single ? 0m : 250m
        };
        context.TaxReturn.Add(taxReturn);

        foreach (var person in people)
        {
            var role = person.Role == "spouse" ? FilerRoleConstants.Spouse : FilerRoleConstants.Primary;
            var filer = AddFiler(context, protector, taxReturn, person, role);

            var document = personas.W2For(person, SeedTaxYear);
            if (document is null) continue;
            AddW2(context, taxReturn, filer, document);
            if (role == FilerRoleConstants.Primary) AddIncomeDocuments(context, taxReturn, filer, index);
            if (role == FilerRoleConstants.Primary && index % 7 == 0) filer.TraditionalIraContribution = 2000m;
            if (role == FilerRoleConstants.Primary && index % 6 == 0)
            {
                // Self-only coverage all year, a small personal contribution and a fully qualified withdrawal.
                filer.HasHsa = true;
                filer.HsaMonthlyCoverage = new string('1', 12);
                filer.HsaPersonalContributions = 1000m;
                filer.HsaDistributions = 400m;
                filer.HsaQualifiedExpensesPaid = 400m;
                filer.HsaFamilyLimitShare = 1m;
            }
        }

        foreach (var dependent in primaryPerson.Dependents)
        {
            context.Dependent.Add(new Dependent
            {
                TaxReturnId = taxReturn.Id,
                FirstName = dependent.FirstName,
                LastName = dependent.LastName,
                DateOfBirth = ToUtc(dependent.DateOfBirth),
                Relationship = DependentRelationshipConstants.Child,
                MonthsLivedWithFiler = 12,
                HasWorkValidSsn = true,
                SsnEncrypted = protector.Protect(dependent.Ssn),
                SsnLast4 = dependent.Ssn[^4..]
            });
        }
    }

    /// <summary>Examples of the other income documents: every third return has a bank interest form, every fifth a long-term stock sale, every seventh a traditional IRA contribution, every sixth an HSA.</summary>
    private static void AddIncomeDocuments(DataContext context, TaxReturn taxReturn, Filer filer, int index)
    {
        if (index % 3 == 0)
        {
            context.IncomeDocument.Add(new IncomeDocument
            {
                TaxReturnId = taxReturn.Id,
                FilerId = filer.Id,
                Kind = IncomeDocumentKindConstants.Interest,
                PayerName = "Demo Savings Bank",
                TaxableInterest = 120m + index
            });
        }

        if (index % 5 == 0)
        {
            context.IncomeDocument.Add(new IncomeDocument
            {
                TaxReturnId = taxReturn.Id,
                FilerId = filer.Id,
                Kind = IncomeDocumentKindConstants.Sale,
                PayerName = "Demo Brokerage",
                Proceeds = 6000m,
                CostBasis = 4500m,
                IsLongTerm = true,
                BasisReportedToIrs = true
            });
        }
    }

    private static Filer AddFiler(DataContext context, SecretProtector protector, TaxReturn taxReturn, MockPerson person, FilerRoleConstants role)
    {
        var filer = new Filer
        {
            TaxReturnId = taxReturn.Id,
            Role = role,
            FirstName = person.FirstName,
            LastName = person.LastName,
            DateOfBirth = ToUtc(person.DateOfBirth),
            SsnEncrypted = protector.Protect(person.Ssn),
            SsnLast4 = person.Ssn[^4..],
            Occupation = person.Profession
        };
        context.Filer.Add(filer);
        return filer;
    }

    private static void AddW2(DataContext context, TaxReturn taxReturn, Filer filer, MockW2Document document)
    {
        var boxes = document.Boxes;
        var w2 = new W2
        {
            TaxReturnId = taxReturn.Id,
            FilerId = filer.Id,
            EmployerName = document.Employer.Name,
            EmployerEin = document.Employer.Ein,
            Box1Wages = boxes.Box1,
            Box2FederalTaxWithheld = boxes.Box2,
            Box3SocialSecurityWages = boxes.Box3,
            Box4SocialSecurityTaxWithheld = boxes.Box4,
            Box5MedicareWages = boxes.Box5,
            Box6MedicareTaxWithheld = boxes.Box6,
            // A 401(k) deferral (code D) means the employer's retirement plan box (13) is checked on the paper W-2.
            IsRetirementPlan = boxes.Box12.Any(e => string.Equals(e.Code, "D", StringComparison.OrdinalIgnoreCase))
        };
        context.W2.Add(w2);

        foreach (var entry in boxes.Box12)
        {
            // Only codes the app has a name for; D (401(k)) and DD (employer health cost) are both on the rules allow-list.
            if (!Enum.TryParse<Box12CodeConstants>(entry.Code, ignoreCase: true, out var code)
                || code == Box12CodeConstants.Unknown
                || !Enum.IsDefined(code))
                continue;

            context.W2Box12Entry.Add(new W2Box12Entry { W2Id = w2.Id, Code = code, Amount = entry.Amount });
        }
    }

    private static DateTime ToUtc(DateOnly date) => new(date.Year, date.Month, date.Day, 0, 0, 0, DateTimeKind.Utc);
}
