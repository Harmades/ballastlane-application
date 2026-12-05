using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Tasked.Api.OpenApi;
using Tasked.Application.Tasks;
using Tasked.Domain.Tasks;
using Tasked.Domain.Users;

namespace Tasked.Api.Contracts;

/// <summary>Task status as it appears on the wire (schema <c>TaskStatus</c>).</summary>
[SchemaName("TaskStatus")]
[JsonConverter(typeof(JsonStringEnumConverter<TaskStatusValue>))]
public enum TaskStatusValue
{
    [JsonStringEnumMemberName("notStarted")]
    NotStarted,

    [JsonStringEnumMemberName("inProgress")]
    InProgress,

    [JsonStringEnumMemberName("completed")]
    Completed,
}

/// <summary>The <c>Task</c> schema: the create request and every task response.</summary>
[SchemaName("Task")]
[ClosedSchema]
public sealed class TaskResource
{
    [ReadOnlyField]
    public required Guid Id { get; init; }

    [Length(1, 200)]
    public required string Title { get; init; }

    [MaxLength(2000)]
    [AllowsNull]
    public string? Description { get; init; }

    public required TaskStatusValue Status { get; init; }

    public required DateOnly DueDate { get; init; }

    [ReadOnlyField]
    public required Guid OwnerId { get; init; }

    [ReadOnlyField]
    public required DateTimeOffset CreatedAt { get; init; }

    [ReadOnlyField]
    public required DateTimeOffset UpdatedAt { get; init; }

    [ReadOnlyField]
    public required string Etag { get; init; }

    public static TaskResource From(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return new()
        {
            Id = task.Id,
            Title = task.Title,
            Description = task.Description,
            Status = (TaskStatusValue)(int)task.Status,
            DueDate = task.DueDate,
            OwnerId = task.OwnerId,
            CreatedAt = task.CreatedAt,
            UpdatedAt = task.UpdatedAt,
            Etag = ETag.Of(task),
        };
    }
}

/// <summary>The <c>TaskPatch</c> schema (documentation only; PATCH bodies are read by <see cref="Http.TaskRequests"/>).</summary>
[SchemaName("TaskPatch")]
[ClosedSchema(MinProperties = 1)]
public sealed class TaskPatchDocument
{
    [Length(1, 200)]
    public string? Title { get; init; }

    [MaxLength(2000)]
    [AllowsNull]
    public string? Description { get; init; }

    public TaskStatusValue? Status { get; init; }

    public DateOnly? DueDate { get; init; }
}

/// <summary>The <c>PagedTasks</c> schema.</summary>
[SchemaName("PagedTasks")]
[ClosedSchema]
public sealed class PagedTasks
{
    public required IReadOnlyList<TaskResource> Value { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [Format("uri")]
    public Uri? NextLink { get; init; }
}

/// <summary>The <c>User</c> schema: the registration request and the profile responses.</summary>
[SchemaName("User")]
[ClosedSchema]
public sealed class UserResource
{
    [ReadOnlyField]
    public required Guid Id { get; init; }

    [Format("email")]
    [MaxLength(254)]
    public required string Email { get; init; }

    [Length(1, 100)]
    public required string DisplayName { get; init; }

    /// <summary>Write-only: present in the schema for registration, never serialized.</summary>
    [WriteOnlyField]
    [Format("password")]
    [Length(8, 128)]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public required string? Password { get; init; }

    [ReadOnlyField]
    public required DateTimeOffset CreatedAt { get; init; }

    public static UserResource From(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new()
        {
            Id = user.Id,
            Email = user.Email.Value,
            DisplayName = user.DisplayName,
            Password = null,
            CreatedAt = user.CreatedAt,
        };
    }
}

/// <summary>The <c>TokenRequest</c> form schema (RFC 6749 § 4.3.2).</summary>
[SchemaName("TokenRequest")]
public sealed class TokenRequestForm
{
    [JsonPropertyName("grant_type")]
    [Const("password")]
    public required string GrantType { get; init; }

    [JsonPropertyName("username")]
    public required string Username { get; init; }

    [JsonPropertyName("password")]
    [Format("password")]
    public required string Password { get; init; }
}

/// <summary>The <c>TokenResponse</c> schema (RFC 6749 § 5.1).</summary>
[SchemaName("TokenResponse")]
public sealed class TokenResponse
{
    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }

    [JsonPropertyName("token_type")]
    [Const("Bearer")]
    public required string TokenType { get; init; }

    [JsonPropertyName("expires_in")]
    public required int ExpiresIn { get; init; }
}

/// <summary>OAuth error codes used by the token endpoint (RFC 6749 § 5.2).</summary>
[JsonConverter(typeof(JsonStringEnumConverter<OAuthErrorCode>))]
public enum OAuthErrorCode
{
    [JsonStringEnumMemberName("invalid_request")]
    InvalidRequest,

    [JsonStringEnumMemberName("invalid_grant")]
    InvalidGrant,

    [JsonStringEnumMemberName("unsupported_grant_type")]
    UnsupportedGrantType,
}

/// <summary>The <c>OAuthError</c> schema (RFC 6749 § 5.2).</summary>
[SchemaName("OAuthError")]
public sealed class OAuthError
{
    [JsonPropertyName("error")]
    [Inline]
    public required OAuthErrorCode Error { get; init; }

    [JsonPropertyName("error_description")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ErrorDescription { get; init; }
}
