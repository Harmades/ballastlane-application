namespace Tasked.Api.Http;

/// <summary>Serves the design-first YAML files as written (TR-51), linked from specs/api into the output.</summary>
internal static class SpecDocuments
{
    private static readonly Dictionary<string, string> Files = new(StringComparer.Ordinal)
    {
        ["tasks"] = "tasks-api.openapi.yaml",
        ["identity"] = "identity-api.openapi.yaml",
    };

    public static IEndpointRouteBuilder MapSpecDocuments(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/openapi/{name}.yaml", (string name) =>
                Files.TryGetValue(name, out var file)
                    ? Results.File(Path.Combine(AppContext.BaseDirectory, "specs", file), "application/yaml")
                    : Results.NotFound())
            .AllowAnonymous()
            .ExcludeFromDescription();
        return endpoints;
    }
}
