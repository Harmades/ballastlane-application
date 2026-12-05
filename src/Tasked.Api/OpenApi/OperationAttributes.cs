namespace Tasked.Api.OpenApi;

/// <summary>A documented response. Status <c>0</c> is the <c>default</c> response.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class ResponseAttribute(int status) : Attribute
{
    public int Status { get; } = status;

    public Type? Type { get; init; }

    public string ContentType { get; init; } = "application/json";

    public string[] Headers { get; init; } = [];

    public string Description { get; init; } = string.Empty;
}

/// <summary>
/// A ProblemDetails response with <c>x-error-code</c>; 401 adds <c>WWW-Authenticate</c> and 429 adds <c>Retry-After</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ProblemResponseAttribute : ResponseAttribute
{
    public ProblemResponseAttribute(int status)
        : base(status)
    {
        Type = typeof(Contracts.ProblemSchema);
        ContentType = "application/problem+json";
        Headers = status switch
        {
            401 => ["WWW-Authenticate", "x-error-code"],
            429 => ["Retry-After", "x-error-code"],
            _ => ["x-error-code"],
        };
    }
}

/// <summary>The documented request body (bodies are read by hand, so the generator can't infer them).</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequestBodyAttribute(Type type, string contentType) : Attribute
{
    public Type Type { get; } = type;

    public string ContentType { get; } = contentType;
}
