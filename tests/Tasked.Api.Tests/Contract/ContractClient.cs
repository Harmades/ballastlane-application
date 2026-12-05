using System.Collections.Concurrent;
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.OpenApi;

namespace Tasked.Api.Tests.Contract;

/// <summary>
/// Sends requests and checks each response against the declared contract (CT-02):
/// status code, content type, body schema and declared headers. Records coverage for CT-03.
/// </summary>
public sealed class ContractClient(HttpClient http) : IDisposable
{
    public static ConcurrentDictionary<string, int> Exercised { get; } = new(StringComparer.Ordinal);

    public HttpClient Http => http;

    public async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var response = await http.SendAsync(request, TestContext.Current.CancellationToken);
        await CheckAsync(request, response);
        return response;
    }

    public Task<HttpResponseMessage> GetAsync(string url) => SendAsync(new HttpRequestMessage(HttpMethod.Get, url));

    public Task<HttpResponseMessage> DeleteAsync(string url) => SendAsync(new HttpRequestMessage(HttpMethod.Delete, url));

    public void Dispose() => http.Dispose();

    private static async Task CheckAsync(HttpRequestMessage request, HttpResponseMessage response)
    {
        var match = await FindOperationAsync(request.Method, request.RequestUri!);
        if (match is null)
        {
            return; // not part of the contract (health, docs)
        }

        var (operation, _) = match.Value;
        var code = ((int)response.StatusCode).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var errors = new List<string>();
        var key = operation.Responses!.ContainsKey(code) ? code : "default";
        if (!operation.Responses.TryGetValue(key, out var declared))
        {
            errors.Add($"status {code} is not declared and there is no default response");
        }
        else
        {
            Exercised.AddOrUpdate($"{operation.OperationId} {key}", 1, (_, n) => n + 1);
            await CheckResponseAsync(declared, response, errors);
        }

        errors.ShouldBeEmpty($"Contract violation for {request.Method} {request.RequestUri!.AbsolutePath} → {code} ({operation.OperationId})");
    }

    private static async Task CheckResponseAsync(IOpenApiResponse declared, HttpResponseMessage response, List<string> errors)
    {
        foreach (var header in declared.Headers?.Keys ?? [])
        {
            if (!response.Headers.Contains(header) && !response.Content.Headers.Contains(header))
            {
                errors.Add($"missing declared header '{header}'");
            }
        }

        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        if (declared.Content is not { Count: > 0 } content)
        {
            if (body.Length > 0)
            {
                errors.Add("a body was returned but none is declared");
            }

            return;
        }

        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (mediaType is null || !content.TryGetValue(mediaType, out var media))
        {
            errors.Add($"content type '{mediaType}' is not one of [{string.Join(", ", content.Keys)}]");
            return;
        }

        if (media.Schema is { } schema && response.StatusCode != HttpStatusCode.NoContent)
        {
            OpenApiSchemaValidator.Validate(JsonNode.Parse(body), schema, "$", errors);
        }
    }

    private static async Task<(OpenApiOperation Operation, string Template)?> FindOperationAsync(HttpMethod method, Uri uri)
    {
        var path = uri.AbsolutePath;
        foreach (var document in await ContractDocuments.GetAsync())
        {
            foreach (var (template, item) in document.Paths)
            {
                var pattern = "^" + Regex.Replace(Regex.Escape(template), @"\\\{[^}]+}", "[^/]+") + "$";
                if (Regex.IsMatch(path, pattern, RegexOptions.None, TimeSpan.FromSeconds(1))
                    && item.Operations!.TryGetValue(method, out var operation))
                {
                    return (operation, template);
                }
            }
        }

        return null;
    }
}
