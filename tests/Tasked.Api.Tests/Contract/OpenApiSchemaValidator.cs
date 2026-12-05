using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.OpenApi;

namespace Tasked.Api.Tests.Contract;

/// <summary>
/// Validates JSON against the JSON Schema subset used by the contracts: type (incl. nullable arrays), const, enum,
/// string lengths, pattern, formats, required, properties, additionalProperties, items, minProperties and writeOnly.
/// </summary>
internal static class OpenApiSchemaValidator
{
    public static void Validate(JsonNode? node, IOpenApiSchema schema, string path, List<string> errors, bool isResponse = true)
    {
        var type = schema.Type;
        if (node is null)
        {
            if (type is { } t && !t.HasFlag(JsonSchemaType.Null))
            {
                errors.Add($"{path}: null is not allowed");
            }

            return;
        }

        if (type is { } expected && !Matches(node, expected))
        {
            errors.Add($"{path}: expected {expected} but was {node.GetValueKind()}");
            return;
        }

        if (schema.Const is { } constant && node.GetValueKind() == System.Text.Json.JsonValueKind.String && node.GetValue<string>() != constant)
        {
            errors.Add($"{path}: expected const '{constant}' but was '{node}'");
        }

        if (schema.Enum is { Count: > 0 } values && !values.Any(v => JsonNode.DeepEquals(v, node)))
        {
            errors.Add($"{path}: '{node.ToJsonString()}' is not one of [{string.Join(", ", values.Select(v => v?.ToJsonString()))}]");
        }

        switch (node)
        {
            case JsonValue value when value.TryGetValue<string>(out var text):
                ValidateString(text, schema, path, errors);
                break;
            case JsonObject obj:
                ValidateObject(obj, schema, path, errors, isResponse);
                break;
            case JsonArray array when schema.Items is { } items:
                for (var i = 0; i < array.Count; i++)
                {
                    Validate(array[i], items, $"{path}[{i}]", errors, isResponse);
                }

                break;
        }
    }

    private static bool Matches(JsonNode node, JsonSchemaType type) => node.GetValueKind() switch
    {
        System.Text.Json.JsonValueKind.String => type.HasFlag(JsonSchemaType.String),
        System.Text.Json.JsonValueKind.Number => type.HasFlag(JsonSchemaType.Number)
            || (type.HasFlag(JsonSchemaType.Integer) && node.AsValue().TryGetValue<long>(out _)),
        System.Text.Json.JsonValueKind.True or System.Text.Json.JsonValueKind.False => type.HasFlag(JsonSchemaType.Boolean),
        System.Text.Json.JsonValueKind.Object => type.HasFlag(JsonSchemaType.Object),
        System.Text.Json.JsonValueKind.Array => type.HasFlag(JsonSchemaType.Array),
        _ => type.HasFlag(JsonSchemaType.Null),
    };

    private static void ValidateString(string text, IOpenApiSchema schema, string path, List<string> errors)
    {
        if (schema.MinLength is { } min && text.Length < min)
        {
            errors.Add($"{path}: shorter than {min}");
        }

        if (schema.MaxLength is { } max && text.Length > max)
        {
            errors.Add($"{path}: longer than {max}");
        }

        if (schema.Pattern is { } pattern && !Regex.IsMatch(text, pattern, RegexOptions.None, TimeSpan.FromSeconds(1)))
        {
            errors.Add($"{path}: '{text}' does not match {pattern}");
        }

        var valid = schema.Format switch
        {
            "uuid" => Guid.TryParse(text, out _),
            "date" => DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
            "date-time" => DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _) && text.Contains('T', StringComparison.Ordinal),
            "uri" => Uri.TryCreate(text, UriKind.Absolute, out _),
            "uri-reference" => Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out _),
            "email" => text.Count(c => c == '@') == 1,
            _ => true,
        };
        if (!valid)
        {
            errors.Add($"{path}: '{text}' is not a valid {schema.Format}");
        }
    }

    private static void ValidateObject(JsonObject obj, IOpenApiSchema schema, string path, List<string> errors, bool isResponse)
    {
        var properties = schema.Properties ?? new Dictionary<string, IOpenApiSchema>();
        foreach (var required in schema.Required ?? new HashSet<string>())
        {
            var writeOnly = properties.TryGetValue(required, out var p) && p.WriteOnly;
            var readOnly = properties.TryGetValue(required, out p) && p.ReadOnly;
            var applies = isResponse ? !writeOnly : !readOnly;
            if (applies && !obj.ContainsKey(required))
            {
                errors.Add($"{path}: missing required property '{required}'");
            }
        }

        if (schema.MinProperties is { } minProperties && obj.Count < minProperties)
        {
            errors.Add($"{path}: fewer than {minProperties} properties");
        }

        foreach (var (name, value) in obj)
        {
            if (properties.TryGetValue(name, out var propertySchema))
            {
                if (isResponse && propertySchema.WriteOnly)
                {
                    errors.Add($"{path}.{name}: write-only property returned in a response");
                }

                Validate(value, propertySchema, $"{path}.{name}", errors, isResponse);
            }
            else if (schema.AdditionalProperties is { } additional)
            {
                Validate(value, additional, $"{path}.{name}", errors, isResponse);
            }
            else if (!schema.AdditionalPropertiesAllowed)
            {
                errors.Add($"{path}: unexpected property '{name}'");
            }
        }
    }
}
