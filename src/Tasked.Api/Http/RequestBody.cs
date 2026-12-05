using System.Text.Json;
using Tasked.Domain.Common;

namespace Tasked.Api.Http;

/// <summary>
/// Reads a JSON object body by hand, so that unknown fields, read-only fields, wrong types and
/// "absent versus null" (merge patch) are all distinguishable and reported with stable codes.
/// </summary>
internal static class RequestBody
{
    public static async Task<Result<JsonElement>> ReadObjectAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body, default, cancellationToken);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return Invalid("The request body must be a JSON object.");
            }

            return document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return Invalid("The request body is not valid JSON.");
        }
    }

    /// <summary>Sorts the members into writable, read-only and unknown; rejects wrong types and unknown names.</summary>
    public static Result<FieldSet> Split(JsonElement body, IReadOnlySet<string> writable, IReadOnlySet<string> readOnly)
    {
        var values = new Dictionary<string, string?>(StringComparer.Ordinal);
        var readOnlySent = new Dictionary<string, string?>(StringComparer.Ordinal);
        var unknown = new List<string>();

        foreach (var property in body.EnumerateObject())
        {
            if (writable.Contains(property.Name))
            {
                if (property.Value.ValueKind is not (JsonValueKind.String or JsonValueKind.Null))
                {
                    return Invalid($"'{property.Name}' must be a string.");
                }

                values[property.Name] = property.Value.ValueKind == JsonValueKind.Null ? null : property.Value.GetString();
            }
            else if (readOnly.Contains(property.Name))
            {
                readOnlySent[property.Name] = property.Value.ValueKind == JsonValueKind.String ? property.Value.GetString() : property.Value.GetRawText();
            }
            else
            {
                unknown.Add(property.Name);
            }
        }

        if (unknown.Count > 0)
        {
            return Error.Validation(ErrorCodes.UnknownField, $"Unknown field(s) for this api-version: {string.Join(", ", unknown)}.");
        }

        return new FieldSet(values, readOnlySent);
    }

    public static Error Invalid(string message) => Error.Validation(ErrorCodes.InvalidRequestBody, message);
}

/// <summary>The writable values that were present (null when sent as null) and the read-only fields that were sent.</summary>
internal sealed record FieldSet(IReadOnlyDictionary<string, string?> Values, IReadOnlyDictionary<string, string?> ReadOnlySent)
{
    public string? this[string name] => Values.GetValueOrDefault(name);

    public Optional<string?> Optional(string name) =>
        Values.TryGetValue(name, out var value) ? Domain.Common.Optional.Of(value) : default;
}
