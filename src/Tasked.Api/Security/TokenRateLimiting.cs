using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Tasked.Api.Http;
using Tasked.Domain.Common;

namespace Tasked.Api.Security;

/// <summary>TR-49 (L-04): a fixed window per client IP and username on the token endpoint.</summary>
internal static class TokenRateLimiting
{
    public const string PolicyName = "token";

    public static IServiceCollection AddTokenRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var permitLimit = configuration.GetValue("RateLimiting:TokenPermitLimit", 5);
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(PolicyName, context => RateLimitPartition.GetFixedWindowLimiter(
                PartitionKey(context),
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitLimit,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
            options.OnRejected = WriteRejectionAsync;
        });
        return services;
    }

    /// <summary>Buffers the form before the limiter runs, so the partition can include the username.</summary>
    public static IApplicationBuilder UseTokenFormBuffering(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (context.Request.HasFormContentType && context.Request.Path.StartsWithSegments("/auth/token", StringComparison.OrdinalIgnoreCase))
        {
            await context.Request.ReadFormAsync(context.RequestAborted);
        }

        await next(context);
    });

    private static string PartitionKey(HttpContext context)
    {
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var username = context.Request.HasFormContentType ? context.Request.Form["username"].ToString().Trim().ToLowerInvariant() : string.Empty;
        return $"{ip}|{username}";
    }

    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;
        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? wait : TimeSpan.FromMinutes(1);
        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        http.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

        var problems = http.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = Problems.Create(StatusCodes.Status429TooManyRequests, ErrorCodes.TooManyRequests, "Too many sign-in attempts. Try again later."),
        });
    }
}
