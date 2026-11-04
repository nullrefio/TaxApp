using Microsoft.AspNetCore.Mvc.Routing;
using Nullref.TaxApp.DataStorage.Services.Core;
using Nullref.TaxApp.WebsiteApi.Controllers;
using Swashbuckle.AspNetCore.Annotations;

namespace Nullref.TaxApp.WebsiteApi.ValidatorTests;

/// <summary>
/// Turns parts of standards.md into failing tests (section 25). DEVIATION: these use plain reflection, not the
/// FluentReflection API the standard asks for, because that API was not available when they were written. Port them
/// when it is; do not add exceptions with try/catch or skipped tests, filter by name with a comment instead.
/// </summary>
public class ConventionTests
{
    private static readonly Assembly Api = typeof(AppControllerBase).Assembly;
    private static readonly Assembly Services = typeof(IServiceConfiguration).Assembly;

    private static IEnumerable<MethodInfo> HttpActions() =>
        Api.GetTypes()
            .Where(t => typeof(AppControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.DeclaredOnly | BindingFlags.Public))
            .Where(m => m.GetCustomAttributes<HttpMethodAttribute>().Any());

    private static void FailIfAny(IEnumerable<string> problems)
    {
        var list = problems.ToList();
        if (list.Count > 0) Assert.Fail(string.Join(Environment.NewLine, list));
    }

    [Fact]
    public void Controller_action_names_match_the_default_api_responses()
        => DefaultApiResponses.CheckControllerActions(Api);

    [Fact]
    public void Every_http_action_has_a_swagger_operation()
        => FailIfAny(HttpActions()
            .Where(m => m.GetCustomAttribute<SwaggerOperationAttribute>() is null)
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name} needs [SwaggerOperation]"));

    [Fact]
    public void Get_actions_have_no_body()
        => FailIfAny(HttpActions()
            .Where(m => m.GetCustomAttributes<HttpGetAttribute>().Any())
            .Where(m => m.GetParameters().Any(p => p.GetCustomAttribute<FromBodyAttribute>() is not null))
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name} is a GET with [FromBody]"));

    [Fact]
    public void Controllers_only_depend_on_the_mediator_base()
        => FailIfAny(Api.GetTypes()
            .Where(t => typeof(AppControllerBase).IsAssignableFrom(t) && !t.IsAbstract)
            .SelectMany(t => t.GetConstructors().Select(c => (t, c)))
            .Where(x => x.c.GetParameters().Any(p => p.ParameterType.Name != "IMediator"))
            .Select(x => $"{x.t.Name} injects services directly; controllers send commands and queries through the mediator only"));

    [Fact]
    public void Services_have_a_scoped_lifetime()
        => FailIfAny(Services.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.Name.EndsWith("Service", StringComparison.Ordinal))
            .Where(t => t.GetInterfaces().Any(i => i.Name == "I" + t.Name))
            .Where(t => t.GetCustomAttribute<ScopedLifetimeAttribute>() is null)
            .Select(t => $"{t.Name} needs [ScopedLifetime]"));

    [Fact]
    public void Service_method_names_do_not_repeat_the_type_or_end_in_async()
        => FailIfAny(Services.GetTypes()
            .Where(t => t.IsInterface && t.Name.StartsWith('I') && t.Name.EndsWith("Service", StringComparison.Ordinal))
            .SelectMany(t => t.GetMethods().Select(m => (t, m)))
            .Where(x =>
            {
                var feature = x.t.Name[1..^"Service".Length];
                return x.m.Name.EndsWith("Async", StringComparison.Ordinal) || (feature.Length > 0 && x.m.Name.EndsWith(feature, StringComparison.Ordinal));
            })
            .Select(x => $"{x.t.Name}.{x.m.Name} repeats the type name or ends in Async"));

    [Fact]
    public void Models_implement_imodel()
        => FailIfAny(ModelTypes()
            .Where(t => !typeof(IModel).IsAssignableFrom(t))
            .Select(t => $"{t.FullName} is in a Models namespace but does not implement IModel"));

    [Fact]
    public void Models_do_not_reference_entities()
        => FailIfAny(ModelTypes()
            .SelectMany(t => t.GetProperties().Select(p => (t, p)))
            .Where(x => IsEntity(x.p.PropertyType) || (x.p.PropertyType.IsGenericType && x.p.PropertyType.GetGenericArguments().Any(IsEntity)))
            .Select(x => $"{x.t.Name}.{x.p.Name} exposes an entity type"));

    private static IEnumerable<Type> ModelTypes() =>
        Services.GetTypes().Where(t =>
            t is { IsClass: true, IsNested: false } && !t.IsAbstract
            && t.Namespace is not null && t.Namespace.EndsWith(".Models", StringComparison.Ordinal)
            && t.GetCustomAttribute<System.Runtime.CompilerServices.CompilerGeneratedAttribute>() is null);

    private static bool IsEntity(Type type) => type.Namespace == "Nullref.TaxApp.DataStorage.Entity";
}
