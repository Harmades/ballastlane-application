using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Tasked.Infrastructure.Security;

/// <summary>JWT settings (TR-41 to TR-43). Bound from the "Jwt" configuration section.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "tasked";

    public string Audience { get; set; } = "tasked-api";

    /// <summary>Base64-encoded HMAC key of at least 256 bits. Comes from a secret parameter, never source control.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int LifetimeMinutes { get; set; } = 60;

    public SymmetricSecurityKey CreateSigningKey() => new(Convert.FromBase64String(SigningKey));
}

/// <summary>Rejects missing values and keys shorter than 256 bits (TR-43).</summary>
public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            failures.Add("Jwt:Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            failures.Add("Jwt:Audience is required.");
        }

        if (options.LifetimeMinutes <= 0)
        {
            failures.Add("Jwt:LifetimeMinutes must be positive.");
        }

        Span<byte> buffer = stackalloc byte[512];
        if (!Convert.TryFromBase64String(options.SigningKey, buffer, out var length) || length < 32)
        {
            failures.Add("Jwt:SigningKey must be a base64 value of at least 256 bits.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
