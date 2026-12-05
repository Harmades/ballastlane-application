using Tasked.Domain.Common;

namespace Tasked.Domain.Users;

/// <summary>Validated registration input (BR-U-01, BR-U-03, BR-U-04). The password is hashed by the caller.</summary>
public sealed record UserRegistration(Email Email, string DisplayName, string Password)
{
    public const int DisplayNameMaxLength = 100;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    public static Result<UserRegistration> Validate(string? email, string? displayName, string? password)
    {
        var errors = new ValidationErrors();
        var validEmail = Email.Validate(email, errors);
        var validName = ValidateDisplayName(displayName, errors);
        var validPassword = ValidatePassword(password, errors);

        return errors.HasErrors
            ? errors.ToError()
            : new UserRegistration(validEmail!, validName!, validPassword!);
    }

    private static string? ValidateDisplayName(string? value, ValidationErrors errors)
    {
        var name = value?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            errors.Add("displayName", "Display name is required.");
            return null;
        }

        if (name.Length > DisplayNameMaxLength)
        {
            errors.Add("displayName", $"Display name must be at most {DisplayNameMaxLength} characters.");
            return null;
        }

        return name;
    }

    private static string? ValidatePassword(string? value, ValidationErrors errors)
    {
        if (string.IsNullOrEmpty(value))
        {
            errors.Add("password", "Password is required.");
            return null;
        }

        if (value.Length is < PasswordMinLength or > PasswordMaxLength)
        {
            errors.Add("password", $"Password must be between {PasswordMinLength} and {PasswordMaxLength} characters.");
            return null;
        }

        if (!value.Any(char.IsLetter) || !value.Any(char.IsDigit))
        {
            errors.Add("password", "Password must contain at least one letter and one digit.");
            return null;
        }

        return value;
    }
}
