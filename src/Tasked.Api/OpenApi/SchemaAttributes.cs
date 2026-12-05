namespace Tasked.Api.OpenApi;

/// <summary>The two OpenAPI document groups served by this host (TR-52).</summary>
public static class ApiDocuments
{
    public const string Tasks = "tasks";
    public const string Identity = "identity";
}

/// <summary>The component name of a type in the generated documents.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Enum)]
public sealed class SchemaNameAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}

/// <summary>Emits <c>additionalProperties: false</c> (and optionally <c>minProperties</c>).</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ClosedSchemaAttribute : Attribute
{
    public int MinProperties { get; init; }
}

/// <summary>Marks a property <c>readOnly</c>: set by the server, still listed in <c>required</c>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ReadOnlyFieldAttribute : Attribute;

/// <summary>Marks a property <c>writeOnly</c>: accepted in requests, never returned.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class WriteOnlyFieldAttribute : Attribute;

/// <summary>Sets the JSON Schema <c>format</c> of a string property.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class FormatAttribute(string format) : Attribute
{
    public string Format { get; } = format;
}

/// <summary>Sets the JSON Schema <c>const</c> of a string property.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ConstAttribute(string value) : Attribute
{
    public string Value { get; } = value;
}

/// <summary>The property accepts <c>null</c> (<c>type: [string, 'null']</c>).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class AllowsNullAttribute : Attribute;

/// <summary>The property is optional but never <c>null</c> when present.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NeverNullAttribute : Attribute;

/// <summary>The property's enum is written inline instead of as a component reference.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class InlineAttribute : Attribute;

/// <summary>The documents whose enum contains this member.</summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class InDocumentsAttribute(params string[] documents) : Attribute
{
    public IReadOnlyList<string> Documents { get; } = documents;
}
