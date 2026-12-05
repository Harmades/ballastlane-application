using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tasked.Api.Contracts;
using Tasked.Api.Http;
using Tasked.Api.Logging;
using Tasked.Api.OpenApi;
using Tasked.Api.Security;
using Tasked.Application.Users;

namespace Tasked.Api.Controllers;

/// <summary>The OAuth 2.0 token endpoint, password grant (TR-40, RFC 6749 § 4.3).</summary>
[ApiController]
[ApiVersion(ApiVersions.V20261201)]
[ApiExplorerSettings(GroupName = ApiDocuments.Identity)]
[Route("auth")]
[Tags("Auth")]
public sealed class AuthController(AuthService auth, ILogger<AuthController> logger) : ControllerBase
{
    public const string FormContentType = "application/x-www-form-urlencoded";

    [AllowAnonymous]
    [EnableRateLimiting(TokenRateLimiting.PolicyName)]
    [HttpPost("token", Name = "Auth_Token")]
    [Consumes(FormContentType)]
    [RequestBody(typeof(TokenRequestForm), FormContentType)]
    [Response(200, Type = typeof(TokenResponse), Headers = ["Cache-Control", "Pragma"])]
    [Response(400, Type = typeof(OAuthError), Description = "OAuth 2.0 error (RFC 6749 § 5.2).")]
    [ProblemResponse(429, Description = "Too many sign-in attempts for this client and username (TR-49).")]
    [ProblemResponse(0)]
    public async Task<IActionResult> TokenAsync(CancellationToken cancellationToken)
    {
        // RFC 6749 § 5.1: token responses must not be cached; errors included.
        Response.Headers.CacheControl = "no-store";
        Response.Headers.Pragma = "no-cache";

        var form = await Request.ReadFormAsync(cancellationToken);
        var grantType = form["grant_type"].ToString();
        var username = form["username"].ToString();
        var password = form["password"].ToString();

        if (grantType.Length == 0 || username.Length == 0 || password.Length == 0)
        {
            return OAuth(OAuthErrorCode.InvalidRequest, "grant_type, username and password are required.");
        }

        if (grantType != "password")
        {
            return OAuth(OAuthErrorCode.UnsupportedGrantType, "Only grant_type=password is supported.");
        }

        var result = await auth.SignInAsync(username, password, cancellationToken);
        if (!result.IsSuccess)
        {
            Log.SignInFailed(logger, Mask.Email(username));
            return OAuth(OAuthErrorCode.InvalidGrant, result.Error!.Message);
        }

        return Ok(new TokenResponse
        {
            AccessToken = result.Value.Token,
            TokenType = "Bearer",
            ExpiresIn = result.Value.ExpiresInSeconds,
        });
    }

    private BadRequestObjectResult OAuth(OAuthErrorCode error, string description) =>
        BadRequest(new OAuthError { Error = error, ErrorDescription = description });
}
