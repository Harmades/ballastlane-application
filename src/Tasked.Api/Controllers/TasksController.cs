using System.Globalization;
using Asp.Versioning;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc;
using Tasked.Api.Contracts;
using Tasked.Api.Http;
using Tasked.Api.OpenApi;
using Tasked.Api.Security;
using Tasked.Application.Tasks;
using Tasked.Domain.Common;

namespace Tasked.Api.Controllers;

/// <summary>The Tasks API (specs/api/tasks-api.openapi.yaml). Every action requires a bearer token (TR-45).</summary>
[ApiController]
[ApiVersion(ApiVersions.V20261201)]
[ApiExplorerSettings(GroupName = ApiDocuments.Tasks)]
[Route("tasks")]
[Tags("Tasks")]
public sealed class TasksController(TaskService tasks) : ControllerBase
{
    private static readonly HashSet<string> ListParameters = new(StringComparer.OrdinalIgnoreCase)
    {
        "api-version", "filter", "orderby", "skip", "maxpagesize",
    };

    [HttpGet(Name = "Tasks_List")]
    [Response(200, Type = typeof(PagedTasks))]
    [ProblemResponse(400)]
    [ProblemResponse(401)]
    [ProblemResponse(0)]
    public async Task<IActionResult> ListAsync(
        [FromQuery] string? filter,
        [FromQuery] string? orderby,
        [FromQuery] int? skip,
        [FromQuery] int? maxpagesize,
        CancellationToken cancellationToken)
    {
        var unknown = Request.Query.Keys.FirstOrDefault(k => !ListParameters.Contains(k));
        if (unknown is not null)
        {
            return this.Problem(400, ErrorCodes.InvalidQueryParameter, $"Unknown query parameter '{unknown}'.");
        }

        var query = TaskQueryParser.Parse(filter, orderby, skip, maxpagesize);
        if (!query.IsSuccess)
        {
            return this.Problem(query.Error!);
        }

        var page = await tasks.ListAsync(User.Id(), query.Value, cancellationToken);
        return Ok(new PagedTasks
        {
            Value = page.Items.Select(TaskResource.From).ToArray(),
            NextLink = page.HasMore ? NextLink(filter, orderby, query.Value.Skip + page.Items.Count, query.Value.MaxPageSize) : null,
        });
    }

    [HttpPost(Name = "Tasks_Create")]
    [Consumes("application/json")]
    [RequestBody(typeof(TaskResource), "application/json")]
    [Response(201, Type = typeof(TaskResource), Headers = ["Location", "ETag"])]
    [ProblemResponse(400)]
    [ProblemResponse(401)]
    [ProblemResponse(0)]
    public async Task<IActionResult> CreateAsync([FromHeader(Name = "x-timezone")] string? timeZone, CancellationToken cancellationToken)
    {
        var body = await RequestBody.ReadObjectAsync(Request, cancellationToken);
        if (!body.IsSuccess)
        {
            return this.Problem(body.Error!);
        }

        var command = TaskRequests.Create(body.Value, timeZone);
        if (!command.IsSuccess)
        {
            return this.Problem(command.Error!);
        }

        var created = await tasks.CreateAsync(User.Id(), command.Value, cancellationToken);
        if (!created.IsSuccess)
        {
            return this.Problem(created.Error!);
        }

        var resource = TaskResource.From(created.Value);
        Response.Headers.ETag = resource.Etag;
        return Created(Absolute($"/tasks/{resource.Id}"), resource);
    }

    [HttpGet("{taskId:guid}", Name = "Tasks_Get")]
    [Response(200, Type = typeof(TaskResource), Headers = ["ETag"])]
    [Response(304, Headers = ["ETag"], Description = "Not modified (the `If-None-Match` value matched).")]
    [ProblemResponse(400)]
    [ProblemResponse(401)]
    [ProblemResponse(404)]
    [ProblemResponse(0)]
    public async Task<IActionResult> GetAsync(
        Guid taskId,
        [FromHeader(Name = "If-None-Match")] string? ifNoneMatch,
        CancellationToken cancellationToken)
    {
        var task = await tasks.GetAsync(User.Id(), taskId, cancellationToken);
        if (!task.IsSuccess)
        {
            return this.Problem(task.Error!);
        }

        var etag = ETag.Of(task.Value);
        Response.Headers.ETag = etag;
        if (Matches(ifNoneMatch, etag))
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return Ok(TaskResource.From(task.Value));
    }

    [HttpPatch("{taskId:guid}", Name = "Tasks_Update")]
    [Consumes("application/merge-patch+json")]
    [RequestBody(typeof(TaskPatchDocument), "application/merge-patch+json")]
    [Response(200, Type = typeof(TaskResource), Headers = ["ETag"])]
    [ProblemResponse(400)]
    [ProblemResponse(401)]
    [ProblemResponse(404)]
    [ProblemResponse(412)]
    [ProblemResponse(415)]
    [ProblemResponse(0)]
    public async Task<IActionResult> UpdateAsync(
        Guid taskId,
        [FromHeader(Name = "x-timezone")] string? timeZone,
        [FromHeader(Name = "If-Match")] string? ifMatch,
        CancellationToken cancellationToken)
    {
        var body = await RequestBody.ReadObjectAsync(Request, cancellationToken);
        if (!body.IsSuccess)
        {
            return this.Problem(body.Error!);
        }

        var command = TaskRequests.Update(body.Value, ifMatch, timeZone);
        if (!command.IsSuccess)
        {
            return this.Problem(command.Error!);
        }

        var updated = await tasks.UpdateAsync(User.Id(), taskId, command.Value, cancellationToken);
        if (!updated.IsSuccess)
        {
            return this.Problem(updated.Error!);
        }

        var resource = TaskResource.From(updated.Value);
        Response.Headers.ETag = resource.Etag;
        return Ok(resource);
    }

    [HttpDelete("{taskId:guid}", Name = "Tasks_Delete")]
    [Response(204, Description = "Deleted, or already absent.")]
    [ProblemResponse(400)]
    [ProblemResponse(401)]
    [ProblemResponse(0)]
    public async Task<IActionResult> DeleteAsync(Guid taskId, CancellationToken cancellationToken)
    {
        await tasks.DeleteAsync(User.Id(), taskId, cancellationToken);
        return NoContent();
    }

    private static bool Matches(string? ifNoneMatch, string etag) =>
        ifNoneMatch is not null && ifNoneMatch.Split(',').Select(v => v.Trim()).Any(v => v == "*" || v == etag || v == "W/" + etag);

    private Uri NextLink(string? filter, string? orderby, int skip, int maxPageSize)
    {
        var query = new QueryBuilder { { "api-version", ApiVersions.V20261201 } };
        if (filter is not null)
        {
            query.Add("filter", filter);
        }

        if (orderby is not null)
        {
            query.Add("orderby", orderby);
        }

        query.Add("skip", skip.ToString(CultureInfo.InvariantCulture));
        query.Add("maxpagesize", maxPageSize.ToString(CultureInfo.InvariantCulture));
        return new Uri(UriHelper.BuildAbsolute(Request.Scheme, Request.Host, Request.PathBase, "/tasks", query.ToQueryString()));
    }

    private Uri Absolute(string path) =>
        new(UriHelper.BuildAbsolute(Request.Scheme, Request.Host, Request.PathBase, path, QueryString.Create("api-version", ApiVersions.V20261201)));
}
