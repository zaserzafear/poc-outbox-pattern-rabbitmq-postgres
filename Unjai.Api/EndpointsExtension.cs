using System.Reflection;
using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Unjai.Api;

internal static class EndpointsExtension
{
    public static void AddEndpointsExtension(this IServiceCollection services)
    {
        // Register all endpoint implementations found in the specified assembly
        var assembly = typeof(EndpointsExtension).Assembly;
        var serviceDescriptors = assembly
            .DefinedTypes
            .Where(type => type.IsClass && !type.IsAbstract && typeof(IEndpoint).IsAssignableFrom(type))
            .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type))
            .ToArray();

        services.TryAddEnumerable(serviceDescriptors);
    }

    public static void MapEndpoints(this IEndpointRouteBuilder app, Assembly assembly, IConfiguration config)
    {
        var versionStrings = config.GetSection("ApiVersions").Get<string[]>() ?? new[] { "1.0" };
        var versions = versionStrings
            .Select(v =>
            {
                var sysVer = Version.Parse(v);   // System.Version
                return new ApiVersion(sysVer.Major, sysVer.Minor);
            })
            .ToArray();

        var apiVersionSetBuilder = app.NewApiVersionSet();

        foreach (var v in versions)
        {
            apiVersionSetBuilder.HasApiVersion(v);
        }

        var apiVersionSet = apiVersionSetBuilder
            .ReportApiVersions()
            .Build();

        var endpointTypes = assembly.GetTypes()
            .Where(t => typeof(IEndpoint).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

        foreach (var type in endpointTypes)
        {
            if (Activator.CreateInstance(type) is not IEndpoint endpoint)
            {
                continue;
            }

            var routePrefix = type.GetPrefixFromClassName();
            var isVersioned = typeof(IVersionedEndpoint).IsAssignableFrom(type);

            var route = isVersioned
                ? $"/api/{routePrefix}/v{{version:apiVersion}}"
                : string.Empty;

            var group = app.MapGroup(route);

            if (isVersioned)
            {
                group.WithApiVersionSet(apiVersionSet);
            }

            endpoint.MapEndpoint(group);
        }
    }

    private static string GetPrefixFromClassName(this Type type)
    {
        var name = type.Name;
        if (name.EndsWith("Endpoint", StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^"Endpoint".Length];
        }

        return name.ToUpperInvariant();
    }
}

public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}

public interface IVersionedEndpoint : IEndpoint
{
}
