using System.Text.Json.Serialization;
using Tasked.Api.OpenApi;

namespace Tasked.Api.Contracts;

/// <summary>
/// The stable error codes (schema <c>ErrorCode</c>). Each member lists the documents whose enum contains it,
/// because the Identity API never returns task-specific codes and vice versa.
/// </summary>
[SchemaName("ErrorCode")]
[JsonConverter(typeof(JsonStringEnumConverter<ErrorCode>))]
public enum ErrorCode
{
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] ValidationFailed,
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] InvalidRequestBody,
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] UnknownField,
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] ReadOnlyField,
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] InvalidQueryParameter,
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] MissingApiVersionParameter,
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] UnsupportedApiVersionValue,
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] Unauthenticated,
    [InDocuments(ApiDocuments.Tasks)] TaskNotFound,
    [InDocuments(ApiDocuments.Identity)] EmailAlreadyRegistered,
    [InDocuments(ApiDocuments.Tasks)] PreconditionFailed,
    [InDocuments(ApiDocuments.Tasks)] UnsupportedMediaType,
    [InDocuments(ApiDocuments.Tasks)] InvalidTimeZone,
    [InDocuments(ApiDocuments.Identity)] TooManyRequests,
    [InDocuments(ApiDocuments.Tasks, ApiDocuments.Identity)] InternalError,
}

/// <summary>
/// Documents the RFC 9457 body with its <c>code</c> extension (schema <c>ProblemDetails</c>).
/// The responses themselves are <see cref="Microsoft.AspNetCore.Mvc.ProblemDetails"/> instances.
/// </summary>
[SchemaName("ProblemDetails")]
public sealed class ProblemSchema
{
    [Format("uri-reference")]
    public required string Type { get; init; }

    public required string Title { get; init; }

    public required int Status { get; init; }

    [NeverNull]
    public string? Detail { get; init; }

    [Format("uri-reference")]
    [NeverNull]
    public string? Instance { get; init; }

    public required ErrorCode Code { get; init; }

    [NeverNull]
    public string? TraceId { get; init; }

    [NeverNull]
    public IDictionary<string, string[]>? Errors { get; init; }
}
