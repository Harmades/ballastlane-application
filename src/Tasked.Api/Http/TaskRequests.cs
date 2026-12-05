using System.Text.Json;
using Tasked.Application.Tasks;
using Tasked.Domain.Common;
using Tasked.Domain.Tasks;

namespace Tasked.Api.Http;

/// <summary>Turns request bodies into Application commands (BR-T-12, TR-56).</summary>
internal static class TaskRequests
{
    private static readonly HashSet<string> Writable = new(StringComparer.Ordinal) { "title", "description", "status", "dueDate" };
    private static readonly HashSet<string> ReadOnly = new(StringComparer.Ordinal) { "id", "ownerId", "createdAt", "updatedAt", "etag" };

    public static Result<CreateTaskCommand> Create(JsonElement body, string? timeZone)
    {
        var split = RequestBody.Split(body, Writable, ReadOnly);
        if (!split.IsSuccess)
        {
            return split.Error!;
        }

        var fields = split.Value;
        var draft = new TaskDraft(fields["title"], fields["description"], fields["status"], fields["dueDate"]);
        return new CreateTaskCommand(draft, fields.ReadOnlySent.Keys.ToArray(), timeZone);
    }

    public static Result<UpdateTaskCommand> Update(JsonElement body, string? ifMatch, string? timeZone)
    {
        if (!body.EnumerateObject().Any())
        {
            return RequestBody.Invalid("The merge patch must contain at least one field.");
        }

        var split = RequestBody.Split(body, Writable, ReadOnly);
        if (!split.IsSuccess)
        {
            return split.Error!;
        }

        var fields = split.Value;
        var patch = new TaskPatch
        {
            Title = fields.Optional("title"),
            Description = fields.Optional("description"),
            Status = fields.Optional("status"),
            DueDate = fields.Optional("dueDate"),
        };
        return new UpdateTaskCommand(patch, fields.ReadOnlySent, ExpectedVersion(ifMatch), timeZone);
    }

    /// <summary><c>*</c> or no header means "any version"; anything unparseable can never match.</summary>
    private static int? ExpectedVersion(string? ifMatch)
    {
        if (string.IsNullOrWhiteSpace(ifMatch) || ifMatch.Trim() == "*")
        {
            return null;
        }

        return ETag.TryParseVersion(ifMatch, out var version) ? version : -1;
    }
}
