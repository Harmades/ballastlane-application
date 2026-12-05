using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Tasked.Domain.Common;

namespace Tasked.Api.Http;

/// <summary>Builds and completes RFC 9457 responses (api-conventions § Errors, TR-55, TR-59).</summary>
internal static class Problems
{
    public const string ContentType = "application/problem+json";
    public const string ErrorCodeHeader = "x-error-code";

    public static ProblemDetails Create(int status, string code, string? detail, IReadOnlyDictionary<string, string[]>? errors = null)
    {
        var problem = new ProblemDetails { Status = status, Detail = detail };
        problem.Extensions["code"] = code;
        if (code == ErrorCodes.ValidationFailed && errors is { Count: > 0 })
        {
            problem.Extensions["errors"] = errors;
        }

        return problem;
    }

    public static ProblemDetails From(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return Create(StatusOf(error.Kind), error.Code, error.Message, error.FieldErrors);
    }

    public static int StatusOf(ErrorKind kind) => kind switch
    {
        ErrorKind.Validation => StatusCodes.Status400BadRequest,
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Conflict => StatusCodes.Status409Conflict,
        ErrorKind.PreconditionFailed => StatusCodes.Status412PreconditionFailed,
        ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
        _ => StatusCodes.Status500InternalServerError,
    };

    /// <summary>
    /// Runs for every ProblemDetails the host writes, ours and the framework's (404 routes, 415, versioning, exceptions):
    /// fills in <c>code</c> when missing, the W3C <c>traceId</c>, <c>instance</c> and the <c>x-error-code</c> header.
    /// </summary>
    public static void Complete(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;
        var http = context.HttpContext;
        var status = problem.Status ?? http.Response.StatusCode;

        // Codes we set are kept; anything else (missing, or Asp.Versioning's own) becomes a catalogue code.
        if (!problem.Extensions.TryGetValue("code", out var value) || value is not string code || !IsCatalogueCode(code))
        {
            code = InferCode(status, problem.Type);
            problem.Extensions["code"] = code;
        }

        problem.Type ??= "about:blank";
        problem.Title ??= Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status);

        if (code != ErrorCodes.ValidationFailed)
        {
            problem.Extensions.Remove("errors");
        }

        if (status == StatusCodes.Status500InternalServerError)
        {
            problem.Detail = "An unexpected error occurred.";
            problem.Extensions.Remove("exception");
        }

        problem.Extensions.Remove("requestId");
        problem.Extensions["traceId"] = (Activity.Current?.TraceId ?? ActivityTraceId.CreateRandom()).ToHexString();
        problem.Instance ??= http.Request.Path.Value;
        http.Response.Headers[ErrorCodeHeader] = code;
        if (status < StatusCodes.Status500InternalServerError)
        {
            var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Tasked.Api.Problems");
            Logging.Log.HandledFailure(logger, status, code);
        }
        if (status == StatusCodes.Status401Unauthorized && !http.Response.Headers.ContainsKey("WWW-Authenticate"))
        {
            http.Response.Headers.WWWAuthenticate = "Bearer";
        }
    }

    private static readonly HashSet<string> Catalogue = typeof(ErrorCodes)
        .GetFields()
        .Where(f => f.IsLiteral)
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToHashSet(StringComparer.Ordinal);

    private static bool IsCatalogueCode(string code) => Catalogue.Contains(code);

    private static string InferCode(int status, string? type) => type switch
    {
        _ when type?.EndsWith("#unspecified", StringComparison.Ordinal) == true => ErrorCodes.MissingApiVersionParameter,
        _ when type?.EndsWith("#unsupported", StringComparison.Ordinal) == true => ErrorCodes.UnsupportedApiVersionValue,
        _ when type?.EndsWith("#invalid", StringComparison.Ordinal) == true => ErrorCodes.UnsupportedApiVersionValue,
        _ when type?.EndsWith("#ambiguous", StringComparison.Ordinal) == true => ErrorCodes.InvalidQueryParameter,
        _ => status switch
        {
            StatusCodes.Status401Unauthorized => ErrorCodes.Unauthenticated,
            StatusCodes.Status404NotFound => ErrorCodes.TaskNotFound,
            StatusCodes.Status412PreconditionFailed => ErrorCodes.PreconditionFailed,
            StatusCodes.Status415UnsupportedMediaType => ErrorCodes.UnsupportedMediaType,
            StatusCodes.Status429TooManyRequests => ErrorCodes.TooManyRequests,
            >= 500 => ErrorCodes.InternalError,
            _ => ErrorCodes.InvalidRequestBody,
        },
    };
}
