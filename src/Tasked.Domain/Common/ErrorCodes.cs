namespace Tasked.Domain.Common;

/// <summary>Stable error codes from the catalogue in specs/business-rules.md. Part of the API contract.</summary>
public static class ErrorCodes
{
    public const string ValidationFailed = nameof(ValidationFailed);
    public const string InvalidRequestBody = nameof(InvalidRequestBody);
    public const string UnknownField = nameof(UnknownField);
    public const string ReadOnlyField = nameof(ReadOnlyField);
    public const string InvalidQueryParameter = nameof(InvalidQueryParameter);
    public const string MissingApiVersionParameter = nameof(MissingApiVersionParameter);
    public const string UnsupportedApiVersionValue = nameof(UnsupportedApiVersionValue);
    public const string Unauthenticated = nameof(Unauthenticated);
    public const string TaskNotFound = nameof(TaskNotFound);
    public const string EmailAlreadyRegistered = nameof(EmailAlreadyRegistered);
    public const string PreconditionFailed = nameof(PreconditionFailed);
    public const string UnsupportedMediaType = nameof(UnsupportedMediaType);
    public const string InvalidTimeZone = nameof(InvalidTimeZone);
    public const string TooManyRequests = nameof(TooManyRequests);
    public const string InternalError = nameof(InternalError);
}
