using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;
using Tasked.Api.Tests.Infrastructure;

namespace Tasked.Api.Tests.Contract;

/// <summary>The design-first contracts (specs/api/*.yaml), loaded once.</summary>
internal static class ContractDocuments
{
    private static readonly Lazy<Task<IReadOnlyList<OpenApiDocument>>> All = new(LoadAllAsync);

    public static string TasksPath => RepoPaths.Spec("api/tasks-api.openapi.yaml");

    public static string IdentityPath => RepoPaths.Spec("api/identity-api.openapi.yaml");

    public static Task<IReadOnlyList<OpenApiDocument>> GetAsync() => All.Value;

    public static async Task<OpenApiDocument> LoadAsync(Stream stream, string format)
    {
        var settings = new OpenApiReaderSettings();
        settings.AddYamlReader();
        var result = await OpenApiDocument.LoadAsync(stream, format, settings);
        result.Diagnostic?.Errors.ShouldBeEmpty();
        return result.Document!;
    }

    private static async Task<IReadOnlyList<OpenApiDocument>> LoadAllAsync()
    {
        var documents = new List<OpenApiDocument>();
        foreach (var path in new[] { TasksPath, IdentityPath })
        {
            await using var stream = File.OpenRead(path);
            documents.Add(await LoadAsync(stream, "yaml"));
        }

        return documents;
    }

    /// <summary>Every (operationId, status) pair declared in the contracts, excluding <c>default</c> and 5xx.</summary>
    public static async Task<IReadOnlySet<string>> DeclaredResponsesAsync()
    {
        var declared = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var document in await GetAsync())
        {
            foreach (var (_, item) in document.Paths)
            {
                foreach (var (_, operation) in item.Operations!)
                {
                    foreach (var code in operation.Responses!.Keys.Where(k => k != "default" && !k.StartsWith('5')))
                    {
                        declared.Add($"{operation.OperationId} {code}");
                    }
                }
            }
        }

        return declared;
    }
}
