using Microsoft.AspNetCore.Diagnostics;
using Tasked.Api.Logging;
using Tasked.Domain.Common;

namespace Tasked.Api.Http;

/// <summary>The single exception handler (TR-55): logs the exception and returns a detail-free 500.</summary>
internal sealed class UnhandledExceptionHandler(IProblemDetailsService problems, ILogger<UnhandledExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            return true; // the client went away; nothing to answer
        }

        Log.UnhandledException(logger, exception);
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = Problems.Create(StatusCodes.Status500InternalServerError, ErrorCodes.InternalError, null),
            Exception = exception,
        });
    }
}

/// <summary>
/// The token endpoint speaks OAuth (RFC 6749 § 5.2), so framework 400s there (missing or unsupported
/// <c>api-version</c>) are written as <c>invalid_request</c> instead of ProblemDetails.
/// </summary>
internal sealed class OAuthProblemWriter : IProblemDetailsWriter
{
    public bool CanWrite(ProblemDetailsContext context) =>
        context.HttpContext.Request.Path.StartsWithSegments("/auth/token", StringComparison.OrdinalIgnoreCase)
        && (context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode) == StatusCodes.Status400BadRequest;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        var response = context.HttpContext.Response;
        response.Headers.Remove(Problems.ErrorCodeHeader);
        response.Headers.CacheControl = "no-store";
        response.Headers.Pragma = "no-cache";
        return new ValueTask(response.WriteAsJsonAsync(
            new Contracts.OAuthError { Error = Contracts.OAuthErrorCode.InvalidRequest, ErrorDescription = context.ProblemDetails.Detail },
            context.HttpContext.RequestAborted));
    }
}
