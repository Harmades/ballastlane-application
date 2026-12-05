using System.Reflection;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Tasked.Api.Contracts;

namespace Tasked.Api.OpenApi;

/// <summary>
/// Closes the gaps between what the generator infers and the design-first contract (testing.md § 1.1):
/// hand-read request bodies, response headers and content types, readOnly/writeOnly, formats and per-document enums.
/// </summary>
internal static class ContractTransformers
{
    public static void Apply(OpenApiOptions options)
    {
        options.CreateSchemaReferenceId = info =>
        {
            var type = Nullable.GetUnderlyingType(info.Type) ?? info.Type;
            return type.GetCustomAttribute<SchemaNameAttribute>()?.Name ?? OpenApiOptions.CreateDefaultSchemaReferenceId(info);
        };
        options.AddOperationTransformer(TransformOperationAsync);
        options.AddSchemaTransformer(TransformSchema);
        options.AddDocumentTransformer((document, context, _) =>
        {
            document.Servers = [];
            return Task.CompletedTask;
        });
    }

    private static async Task TransformOperationAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<RequestBodyAttribute>().FirstOrDefault() is { } body)
        {
            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    [body.ContentType] = new() { Schema = await ReferenceAsync(body.Type, context, cancellationToken) },
                },
            };
        }

        var responses = metadata.OfType<ResponseAttribute>().ToArray();
        if (responses.Length == 0)
        {
            return;
        }

        operation.Responses = [];
        foreach (var response in responses)
        {
            var key = response.Status == 0 ? "default" : response.Status.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var documented = new OpenApiResponse
            {
                Description = response.Description.Length > 0 ? response.Description : DefaultDescription(response.Status),
                Headers = response.Headers.ToDictionary(
                    h => h,
                    IOpenApiHeader (_) => new OpenApiHeader { Schema = new OpenApiSchema { Type = JsonSchemaType.String } }),
            };
            if (response.Type is { } type)
            {
                documented.Content = new Dictionary<string, OpenApiMediaType>
                {
                    [response.ContentType] = new() { Schema = await ReferenceAsync(type, context, cancellationToken) },
                };
            }

            operation.Responses[key] = documented;
        }
    }

    /// <summary>
    /// Registers <paramref name="type"/> as a component (once) and returns a reference to it. The generator inlines nested
    /// types here, so properties whose type has a <see cref="SchemaNameAttribute"/> are replaced by references too.
    /// </summary>
    private static async Task<IOpenApiSchema> ReferenceAsync(Type type, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var name = type.GetCustomAttribute<SchemaNameAttribute>()?.Name
            ?? throw new InvalidOperationException($"{type.Name} needs a [SchemaName].");
        var document = context.Document!;
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        if (!document.Components.Schemas.ContainsKey(name))
        {
            var schema = (OpenApiSchema)await context.GetOrCreateSchemaAsync(type, null, cancellationToken);
            document.AddComponent<IOpenApiSchema>(name, schema);
            await ReferenceNamedPropertiesAsync(type, schema, context, cancellationToken);
        }

        return new OpenApiSchemaReference(name, document);
    }

    private static async Task ReferenceNamedPropertiesAsync(Type type, OpenApiSchema schema, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (schema.Properties is null)
        {
            return;
        }

        var json = context.ApplicationServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        foreach (var property in json.GetTypeInfo(type).Properties)
        {
            var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            var element = ElementType(propertyType);
            var named = element ?? propertyType;
            if (named.GetCustomAttribute<SchemaNameAttribute>() is null
                || property.AttributeProvider?.IsDefined(typeof(InlineAttribute), inherit: false) == true)
            {
                continue;
            }

            var reference = await ReferenceAsync(named, context, cancellationToken);
            schema.Properties[property.Name] = element is null ? reference : new OpenApiSchema { Type = JsonSchemaType.Array, Items = reference };
        }
    }

    private static Type? ElementType(Type type) =>
        type == typeof(string) ? null
        : type.IsArray ? type.GetElementType()
        : type.GetInterfaces().Append(type)
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))?.GetGenericArguments()[0];

    private static Task TransformSchema(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = Nullable.GetUnderlyingType(context.JsonTypeInfo.Type) ?? context.JsonTypeInfo.Type;

        if (type.IsEnum && schema.Enum is { Count: > 0 })
        {
            schema.Type = JsonSchemaType.String; // wire enums are strings (TR-54), also when written inline
        }

        if (context.JsonPropertyInfo is { AttributeProvider: { } provider })
        {
            ApplyPropertyAttributes(schema, provider);
            return Task.CompletedTask;
        }

        if (type.GetCustomAttribute<SchemaNameAttribute>() is not null && !type.IsEnum)
        {
            // UnmappedMemberHandling.Disallow (TR-54) closes every schema; the contract closes only some.
            var closed = type.GetCustomAttribute<ClosedSchemaAttribute>();
            schema.AdditionalPropertiesAllowed = closed is null;
            schema.AdditionalProperties = null;
            if (closed is { MinProperties: > 0 })
            {
                schema.MinProperties = closed.MinProperties;
            }
        }

        if (type == typeof(ErrorCode))
        {
            // Each document lists only the codes its operations can return.
            var inDocument = typeof(ErrorCode).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.GetCustomAttribute<InDocumentsAttribute>()?.Documents.Contains(context.DocumentName) == true)
                .Select(f => f.Name)
                .ToHashSet(StringComparer.Ordinal);
            schema.Enum = schema.Enum?.Where(v => v is not null && inDocument.Contains(v.GetValue<string>())).ToList();
        }

        return Task.CompletedTask;
    }

    private static void ApplyPropertyAttributes(OpenApiSchema schema, ICustomAttributeProvider provider)
    {
        bool Has<T>() => provider.IsDefined(typeof(T), inherit: false);
        T? Get<T>() where T : Attribute => provider.GetCustomAttributes(typeof(T), inherit: false).OfType<T>().FirstOrDefault();

        if (Has<ReadOnlyFieldAttribute>())
        {
            schema.ReadOnly = true;
        }

        if (Has<WriteOnlyFieldAttribute>())
        {
            schema.WriteOnly = true;
        }

        if (Get<FormatAttribute>() is { } format)
        {
            schema.Format = format.Format;
        }

        if (Get<ConstAttribute>() is { } constant)
        {
            schema.Const = constant.Value;
        }

        if (Has<AllowsNullAttribute>())
        {
            schema.Type |= JsonSchemaType.Null;
        }
        else if (schema.Type is { } t && t.HasFlag(JsonSchemaType.Null))
        {
            // Optional means "may be absent", not "may be null", unless [AllowsNull] says so.
            schema.Type = t & ~JsonSchemaType.Null;
        }
    }

    private static string DefaultDescription(int status) => status switch
    {
        0 => "Unexpected error. Details are not exposed; use `traceId`.",
        _ => Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status),
    };
}
