namespace Tasked.Domain.Common;

/// <summary>Collects field errors so every failure is reported together (BR-T-14).</summary>
public sealed class ValidationErrors
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);

    public bool HasErrors => _errors.Count > 0;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = [];
            _errors[field] = messages;
        }

        messages.Add(message);
    }

    public Error ToError(string message = "One or more validation errors occurred.") =>
        Error.Validation(
            ErrorCodes.ValidationFailed,
            message,
            _errors.ToDictionary(e => e.Key, e => e.Value.ToArray(), StringComparer.Ordinal));
}
