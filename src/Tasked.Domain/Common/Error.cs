namespace Tasked.Domain.Common;

/// <summary>An expected failure with a stable <see cref="Code"/> (TR-25).</summary>
public sealed record Error(string Code, string Message, ErrorKind Kind, IReadOnlyDictionary<string, string[]> FieldErrors)
{
    private static readonly IReadOnlyDictionary<string, string[]> NoFieldErrors = new Dictionary<string, string[]>();

    public static Error Validation(string code, string message, IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
        new(code, message, ErrorKind.Validation, fieldErrors ?? NoFieldErrors);

    public static Error NotFound(string code, string message) => new(code, message, ErrorKind.NotFound, NoFieldErrors);

    public static Error Conflict(string code, string message) => new(code, message, ErrorKind.Conflict, NoFieldErrors);

    public static Error PreconditionFailed(string message) =>
        new(ErrorCodes.PreconditionFailed, message, ErrorKind.PreconditionFailed, NoFieldErrors);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorKind.Unauthorized, NoFieldErrors);
}
