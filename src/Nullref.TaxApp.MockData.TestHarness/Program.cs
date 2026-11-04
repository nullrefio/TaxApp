using Microsoft.Extensions.Configuration;
using Nullref.EFCore.Extensions;
using Nullref.TaxApp.Infrastructure.ConfigurationProviders;
using Serilog;

namespace Nullref.TaxApp.MockData.TestHarness;

/// <summary>
/// Runs <see cref="MockDataSeeder"/> against a real PostgreSQL database.
/// </summary>
/// <remarks>
/// <b>This is destructive.</b> With <c>MockData:PurgeData</c> true — the default — it deletes every
/// account, return, filer, dependent, W-2 and calculation in the target database before rebuilding
/// them. Check which database <c>ConnectionStrings:Default</c> points at before running it. It always
/// targets PostgreSQL: no connection string means exit code 1.
/// </remarks>
public class Program
{
    public static int Main(string[] args)
    {
        var configuration = new ConfigurationBuilder().StandardConfig(args).Build();

        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.FromLogContext()
            .CreateLogger();

        try
        {
            var connectionString = configuration.GetConnectionString("Default");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                Log.Fatal(
                    "No ConnectionStrings:Default value found. Set it in appsettings.json, in " +
                    "appsettings.development.json, or as the ConnectionStrings__Default environment variable.");
                return 1;
            }

            var purgeData = configuration.GetValue("MockData:PurgeData", true);
            var smallTest = configuration.GetValue("MockData:SmallTest", false);

            var options = new DbContextOptionsBuilder<DataContext>()
                .UseTaxAppNpgsql(connectionString)
                .Options;

            using var context = new DataContext(new ContextStartup(null), options);
            using var loggerFactory = LoggerFactory.Create(builder => builder.AddSerilog());
            var logger = loggerFactory.CreateLogger<Program>();

            Log.Information("Seeding PostgreSQL (purgeData: {PurgeData}, smallTest: {SmallTest})...", purgeData, smallTest);

            var started = DateTime.UtcNow;
            MockDataSeeder.Seed(context, purgeData, logger, smallTest);
            var elapsed = DateTime.UtcNow - started;

            Log.Information(
                "Seed complete in {Seconds:F1}s — {Accounts} accounts, {Returns} returns, {W2s} W-2s.",
                elapsed.TotalSeconds,
                context.UserAccount.Count(),
                context.TaxReturn.Count(),
                context.W2.Count());

            Log.Information(
                "Demo logins: demo1@{Domain} … (password: {Password}). Run the API with DataProtection__KeyId={KeyId} and DataProtection__Key={Key} so seeded SSNs decrypt.",
                MockDataSeeder.DemoEmailDomain, MockDataSeeder.DemoPassword, MockDataSeeder.DemoKeyId, MockDataSeeder.DemoKeyBase64);

            return 0;
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Seeding failed");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
