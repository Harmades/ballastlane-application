using System.Globalization;
using Tasked.Domain.Tasks;

namespace Tasked.Application.Tasks;

/// <summary>Entity tags derived from the task version, for example <c>"3"</c> (BR-T-10).</summary>
public static class ETag
{
    public static string Of(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return Of(task.Version);
    }

    public static string Of(int version) => $"\"{version.ToString(CultureInfo.InvariantCulture)}\"";

    /// <summary>Parses a strong or weak ETag back to a version. Returns false for anything else.</summary>
    public static bool TryParseVersion(string? etag, out int version)
    {
        version = 0;
        if (etag is null)
        {
            return false;
        }

        var value = etag.Trim();
        if (value.StartsWith("W/", StringComparison.Ordinal))
        {
            value = value[2..];
        }

        return value.Length > 2 && value[0] == '"' && value[^1] == '"'
            && int.TryParse(value.AsSpan(1, value.Length - 2), NumberStyles.None, CultureInfo.InvariantCulture, out version);
    }
}
