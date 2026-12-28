using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using NodaTime;
using NodaTime.Serialization.SystemTextJson;
using Nullref.Common.Caching;
using Nullref.Common.DependencyInjection;
using Nullref.EFCore.Extensions;
using Nullref.TaxApp.DataStorage.Services.Core;
using Nullref.TaxApp.Forms;
using Nullref.TaxApp.Forms.W2Import;
using Nullref.TaxApp.Infrastructure.Security;
using Nullref.TaxApp.TaxEngine.Rules;
using Nullref.TaxApp.WebsiteApi.Controllers;
using Nullref.TaxApp.WebsiteApi.Exceptions;
using Nullref.TaxApp.WebsiteApi.Middleware;
using Serilog;

[assembly: ApiConventionType(typeof(DefaultApiResponses))]

namespace Nullref.TaxApp.WebsiteApi;

public sealed class Startup
{
    private readonly IWebHostEnvironment _environment;

    public Startup(IConfiguration configuration, IWebHostEnvironment environment)
    {
        Configuration = configuration;
        _environment = environment;
    }

    private IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(x =>
            {
                // Enums go on the wire as names, not integers. The numeric values are contractual in
                // the database; the JSON contract is the name.
                x.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                x.JsonSerializerOptions.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);
            });

        // Tax data: no AllowAnyOrigin. Only the configured website origins may call the API from a browser.
        var allowedOrigins = Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options =>
        {
            options.AddDefaultPolicy(policy =>
            {
                if (allowedOrigins.Length > 0)
                    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
            });
        });

        // PostgreSQL when a connection string is configured, otherwise an empty in-memory database so
        // the API boots without one. Startup neither migrates nor seeds: schema comes from the
        // migration runner, and a real database gets its dataset from the MockData.TestHarness.
        services.AddScoped<IContextStartup>(_ => new ContextStartup(null));
        var connectionString = Configuration.GetConnectionString("Default");
        services.AddDbContext<DataContext>((sp, options) =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
                options.UseTaxAppNpgsql(connectionString);
            else
                options.UseInMemoryDatabase("taxapp");
        });

        services.AddScoped<ICacheProvider, MemoryCacheProvider>();

        // The one clock every service reads through IServiceConfiguration.DateService.
        services.AddSingleton<IDateService, DateService>();

        // One caller context per request, reachable under both of its shapes. Registering the concrete
        // type once and forwarding the interface to it guarantees the instance UserContextMiddleware
        // writes UserId on is the instance every service reads it back from.
        services.AddScoped<UserContextModel>();
        services.AddScoped<IUserContextService>(sp => sp.GetRequiredService<UserContextModel>());

        // Encryption of SSNs and bank numbers at rest. Fails at startup when the key is missing rather
        // than on the first save of a return.
        var dataProtection = Configuration.GetSection(DataProtectionSettings.SectionName).Get<DataProtectionSettings>() ?? new DataProtectionSettings();
        services.AddSingleton(dataProtection);
        services.AddSingleton<ISecretProtector>(SecretProtector.FromSettings(dataProtection));

        // The tax rules, loaded and validated once. A bad rules file stops the API here, not on a taxpayer's calculation.
        services.AddSingleton<ITaxYearRulesProvider>(new TaxYearRulesProvider());

        // The printable packet. The IRS PDFs are embedded in the Forms assembly; nothing is stored.
        services.AddSingleton<IFormTemplateProvider, EmbeddedFormTemplateProvider>();
        services.AddSingleton(sp => WhereToFile.LoadEmbedded(2025));
        services.AddSingleton<PacketBuilder>();
        // Reads uploaded W-2 PDFs so a return can be started from one. Stateless; nothing is stored.
        services.AddSingleton<IW2Parser, W2PdfParser>();

        // Local JWT auth: tokens are minted by the account service with this same signing key, issuer
        // and audience.
        var jwtSettings = Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        var signingKey = jwtSettings.RequireSigningKey();
        if (string.IsNullOrWhiteSpace(jwtSettings.Audience))
        {
            // An empty Audience makes the JWT library omit the aud claim, and with ValidateAudience on
            // every authenticated call 401s straight after a successful login.
            throw new InvalidOperationException("Jwt:Audience is not configured.");
        }
        services.AddSingleton(jwtSettings);

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                };
            });
        services.AddAuthorization();

        services.AddHttpClient();

        services.InstallServicesAllAssemblies(Configuration, Assembly.GetExecutingAssembly()
            .ToAssemblies()
            .Include<ServiceConfiguration>());
    }

    public void Configure(WebApplication app)
    {
        app.UseSerilogRequestLogging();

        app.UseSecurityHeaders();

        // UseDeveloperExceptionPage must be registered before ConfigureExceptionHandler: middleware
        // registered later runs closer to the endpoint, so the developer page registered after our
        // handler would swallow ForbiddenException and friends into a generic 500.
        if (_environment.IsDevelopment())
        {
            app.UseSwagger(c =>
            {
                c.RouteTemplate = "api/swagger/{documentName}/swagger.json";
            });

            app.UseSwaggerUI(c =>
            {
                c.RoutePrefix = "api/swagger";
                c.SwaggerEndpoint("v1/swagger.json", "Nullref TaxApp API");
            });

            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseHsts();
        }

        app.ConfigureExceptionHandler();

        app.UseCors();

        app.UseRateLimiter();

        app.UseAuthentication();

        // After UseAuthentication, or HttpContext.User carries no claims yet; before UseAuthorization,
        // so the caller is already on IUserContextService when any policy or endpoint runs.
        app.UseUserContext();
        app.UseBrowserSession();

        app.UseAuthorization();

        app.MapControllers();
    }
}
