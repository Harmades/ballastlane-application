using System.Globalization;
using Microsoft.OpenApi;

namespace Tasked.Api.Tests.Contract;

/// <summary>
/// Reduces a document to comparable lines (testing.md § 1.1): operations, parameters, request bodies,
/// responses and component schemas. Descriptions, examples, titles, servers, extensions and ordering are ignored.
/// </summary>
internal static class OpenApiNormalizer
{
    public static SortedSet<string> Normalize(OpenApiDocument document)
    {
        var lines = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var (path, item) in document.Paths)
        {
            foreach (var (method, operation) in item.Operations!)
            {
                var op = $"{method.Method.ToUpperInvariant()} {path}";
                lines.Add($"{op} operationId={operation.OperationId}");

                var parameters = (item.Parameters ?? []).Concat(operation.Parameters ?? []);
                foreach (var parameter in parameters)
                {
                    lines.Add($"{op} parameter {parameter.In}:{parameter.Name?.ToLowerInvariant()} required={parameter.Required} {Type(parameter.Schema)}");
                }

                if (operation.RequestBody is { } body)
                {
                    foreach (var (contentType, media) in body.Content ?? new Dictionary<string, OpenApiMediaType>())
                    {
                        lines.Add($"{op} request required={body.Required} {contentType} {Ref(media.Schema)}");
                    }
                }

                foreach (var (status, response) in operation.Responses ?? [])
                {
                    lines.Add($"{op} response {status}");
                    foreach (var (contentType, media) in response.Content ?? new Dictionary<string, OpenApiMediaType>())
                    {
                        lines.Add($"{op} response {status} {contentType} {Ref(media.Schema)}");
                    }

                    foreach (var header in response.Headers?.Keys ?? [])
                    {
                        lines.Add($"{op} response {status} header {header.ToLowerInvariant()}");
                    }
                }
            }
        }

        foreach (var (name, schema) in document.Components?.Schemas ?? new Dictionary<string, IOpenApiSchema>())
        {
            AddSchema(lines, name, schema);
        }

        return lines;
    }

    private static void AddSchema(SortedSet<string> lines, string name, IOpenApiSchema schema)
    {
        lines.Add($"schema {name} {Type(schema)}{Flags(schema)}");
        if (schema.Required is { Count: > 0 } required)
        {
            lines.Add($"schema {name} required=[{string.Join(",", required.Order(StringComparer.Ordinal))}]");
        }

        if (!schema.AdditionalPropertiesAllowed)
        {
            lines.Add($"schema {name} additionalProperties=false");
        }

        if (schema.AdditionalProperties is { } additional)
        {
            lines.Add($"schema {name} additionalProperties={Ref(additional)}");
        }

        foreach (var (property, propertySchema) in schema.Properties ?? new Dictionary<string, IOpenApiSchema>())
        {
            lines.Add($"schema {name}.{property} {Ref(propertySchema)}{Flags(propertySchema)}");
        }
    }

    private static string Flags(IOpenApiSchema schema)
    {
        var flags = string.Empty;
        if (schema.Enum is { Count: > 0 } values)
        {
            flags += $" enum=[{string.Join(",", values.Select(v => v?.ToJsonString()).Order(StringComparer.Ordinal))}]";
        }

        if (schema.Const is { } constant)
        {
            flags += $" const={constant}";
        }

        if (schema.ReadOnly)
        {
            flags += " readOnly";
        }

        if (schema.WriteOnly)
        {
            flags += " writeOnly";
        }

        return flags;
    }

    /// <summary>A reference by name, an array of a reference, or the inline type.</summary>
    private static string Ref(IOpenApiSchema? schema) => schema switch
    {
        null => "none",
        OpenApiSchemaReference reference => "$" + reference.Reference.Id,
        _ when schema.Type is { } t && t.HasFlag(JsonSchemaType.Array) => $"array<{Ref(schema.Items)}>",
        _ => Type(schema),
    };

    private static string Type(IOpenApiSchema? schema)
    {
        if (schema is OpenApiSchemaReference reference)
        {
            return "$" + reference.Reference.Id;
        }

        if (schema?.Type is not { } type)
        {
            return "type=any";
        }

        var names = Enum.GetValues<JsonSchemaType>()
            .Where(t => type.HasFlag(t))
            .Select(t => t.ToString().ToLower(CultureInfo.InvariantCulture))
            .Order(StringComparer.Ordinal);
        return $"type={string.Join("|", names)}" + (schema.Format is { } format ? $" format={format}" : string.Empty);
    }
}
