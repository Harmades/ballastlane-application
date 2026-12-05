using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Tasked.Api.Security;

internal static class ClaimsPrincipalExtensions
{
    /// <summary>The caller's user id from the <c>sub</c> claim (TR-41). Only called on authenticated requests.</summary>
    public static Guid Id(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id
            : throw new InvalidOperationException("The authenticated principal has no valid 'sub' claim.");
}
