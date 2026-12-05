namespace Tasked.Api.Logging;

/// <summary>Structured log messages (TR-85). Never passwords, tokens, Authorization headers or bodies.</summary>
internal static partial class Log
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Information, Message = "User {UserId} registered as {MaskedEmail}")]
    public static partial void UserRegistered(ILogger logger, Guid userId, string maskedEmail);

    [LoggerMessage(EventId = 1002, Level = LogLevel.Warning, Message = "Sign-in failed for {MaskedEmail}")]
    public static partial void SignInFailed(ILogger logger, string maskedEmail);

    [LoggerMessage(EventId = 1003, Level = LogLevel.Warning, Message = "Request failed with {StatusCode} {ErrorCode}")]
    public static partial void HandledFailure(ILogger logger, int statusCode, string errorCode);

    [LoggerMessage(EventId = 1004, Level = LogLevel.Error, Message = "Unhandled exception")]
    public static partial void UnhandledException(ILogger logger, Exception exception);
}

/// <summary>Masks personal data before it is logged (TR-85).</summary>
internal static class Mask
{
    /// <summary><c>maya@example.com</c> → <c>m***@example.com</c>.</summary>
    public static string Email(string? email)
    {
        if (string.IsNullOrEmpty(email))
        {
            return "(none)";
        }

        var at = email.IndexOf('@', StringComparison.Ordinal);
        return at <= 0 ? "***" : $"{email[0]}***{email[at..]}";
    }
}
