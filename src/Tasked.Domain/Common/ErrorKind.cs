namespace Tasked.Domain.Common;

/// <summary>Category of an expected failure. The API maps each kind to one HTTP status.</summary>
public enum ErrorKind
{
    Validation,
    NotFound,
    Conflict,
    PreconditionFailed,
    Unauthorized,
}
