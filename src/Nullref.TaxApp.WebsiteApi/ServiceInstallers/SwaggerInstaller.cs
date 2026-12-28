using System.Reflection;
using Nullref.Common.DependencyInjection;
using Nullref.Common.SwaggerConfiguration;

namespace Nullref.TaxApp.WebsiteApi.ServiceInstallers;

public class SwaggerInstaller : IServiceInstaller
{
    public void InstallServices(IServiceCollection services, IConfiguration configuration, Dictionary<string, string> bag, params Assembly[] assemblies)
        => InstallServices(services, configuration, assemblies);

    public void InstallServices(IServiceCollection services, IConfiguration configuration, params Assembly[] assemblies)
    {
        services.AddApiVersioning();
        services.AddVersionedApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        services.Configure(new SwaggerInfo
        {
            Company = "Nullref",
            Title = "Nullref TaxApp API",
            Description = "REST API for the W-2 federal tax wizard: accounts, returns, W-2 entry, calculation and Form 1040 output.",
            ContactUrl = "https://nullref.io",
            CompanyUrl = "https://nullref.io",
            Email = "cdavis@nullref.io",
            TermsUrl = "https://nullref.io",
            AllowAuthorization = true,
            ApiVersion = "v1",
            AppVersion = AppVersionInfo.AssemblyInfoVersion,
            EnableAnnotationsForInheritance = true,
            EnableAnnotationsForPolymorphism = true,
        });

        services.ConfigureSwaggerGen(options =>
            options.CustomSchemaIds(type => type.FullName?.Replace('+', '.')));
    }

    internal static class AppVersionInfo
    {
        public static string AssemblyInfoVersion =>
            GetAssemblyAttribute<AssemblyInformationalVersionAttribute>()
            .InformationalVersion?.Split('+').First() ?? "0";

        private static T GetAssemblyAttribute<T>() where T : Attribute =>
            typeof(AppVersionInfo).Assembly.GetCustomAttribute<T>().ThrowIfArgumentNull();
    }
}
