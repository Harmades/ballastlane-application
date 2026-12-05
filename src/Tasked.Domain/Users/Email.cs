using System.Net.Mail;
using Tasked.Domain.Common;

namespace Tasked.Domain.Users;

/// <summary>An email address with its case-insensitive lookup form (BR-U-01, BR-U-02).</summary>
public sealed record Email
{
    public const int MaxLength = 254;

    private Email(string value)
    {
        Value = value;
        Normalized = value.ToLowerInvariant();
    }

    public string Value { get; }

    public string Normalized { get; }

    public static Result<Email> Create(string? value)
    {
        var errors = new ValidationErrors();
        var email = Validate(value, errors);
        return email is null ? errors.ToError() : email;
    }

    internal static Email? Validate(string? value, ValidationErrors errors)
    {
        var email = value?.Trim();
        if (string.IsNullOrEmpty(email))
        {
            errors.Add("email", "Email is required.");
            return null;
        }

        if (email.Length > MaxLength)
        {
            errors.Add("email", $"Email must be at most {MaxLength} characters.");
            return null;
        }

        var valid = email.Count(c => c == '@') == 1
            && MailAddress.TryCreate(email, out var parsed)
            && string.Equals(parsed.Address, email, StringComparison.Ordinal);
        if (!valid)
        {
            errors.Add("email", "Email must be a valid email address.");
            return null;
        }

        return new Email(email);
    }

    public static Email Rehydrate(string value) => new(value);
}
