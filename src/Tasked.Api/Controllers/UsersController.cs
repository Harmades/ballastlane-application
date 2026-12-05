using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Tasked.Api.Contracts;
using Tasked.Api.Http;
using Tasked.Api.Logging;
using Tasked.Api.OpenApi;
using Tasked.Api.Security;
using Tasked.Application.Users;

namespace Tasked.Api.Controllers;

/// <summary>Registration and profile (specs/api/identity-api.openapi.yaml).</summary>
[ApiController]
[ApiVersion(ApiVersions.V20261201)]
[ApiExplorerSettings(GroupName = ApiDocuments.Identity)]
[Route("users")]
[Tags("Users")]
public sealed class UsersController(UserService users, ILogger<UsersController> logger) : ControllerBase
{
    private static readonly HashSet<string> Writable = new(StringComparer.Ordinal) { "email", "displayName", "password" };
    private static readonly HashSet<string> ReadOnly = new(StringComparer.Ordinal) { "id", "createdAt" };

    [AllowAnonymous]
    [HttpPost(Name = "Users_Register")]
    [Consumes("application/json")]
    [RequestBody(typeof(UserResource), "application/json")]
    [Response(201, Type = typeof(UserResource), Headers = ["Location"])]
    [ProblemResponse(400)]
    [ProblemResponse(409, Description = "The email is already registered.")]
    [ProblemResponse(0)]
    public async Task<IActionResult> RegisterAsync(CancellationToken cancellationToken)
    {
        var body = await RequestBody.ReadObjectAsync(Request, cancellationToken);
        if (!body.IsSuccess)
        {
            return this.Problem(body.Error!);
        }

        var split = RequestBody.Split(body.Value, Writable, ReadOnly);
        if (!split.IsSuccess)
        {
            return this.Problem(split.Error!);
        }

        if (split.Value.ReadOnlySent.Count > 0)
        {
            return this.Problem(StatusCodes.Status400BadRequest, Domain.Common.ErrorCodes.ReadOnlyField,
                $"Read-only fields cannot be set: {string.Join(", ", split.Value.ReadOnlySent.Keys)}.");
        }

        var fields = split.Value;
        var registered = await users.RegisterAsync(fields["email"], fields["displayName"], fields["password"], cancellationToken);
        if (!registered.IsSuccess)
        {
            return this.Problem(registered.Error!);
        }

        Log.UserRegistered(logger, registered.Value.Id, Mask.Email(registered.Value.Email.Value));
        var location = UriHelper.BuildAbsolute(Request.Scheme, Request.Host, Request.PathBase, "/users/me", QueryString.Create("api-version", ApiVersions.V20261201));
        return Created(new Uri(location), UserResource.From(registered.Value));
    }

    [HttpGet("me", Name = "Users_GetMe")]
    [Response(200, Type = typeof(UserResource))]
    [ProblemResponse(400)]
    [ProblemResponse(401)]
    [ProblemResponse(0)]
    public async Task<IActionResult> GetMeAsync(CancellationToken cancellationToken)
    {
        var user = await users.GetAsync(User.Id(), cancellationToken);
        return user.IsSuccess ? Ok(UserResource.From(user.Value)) : this.Problem(user.Error!);
    }
}
