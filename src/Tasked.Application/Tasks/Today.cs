using Tasked.Domain.Common;

namespace Tasked.Application.Tasks;

/// <summary>Computes "today" in the caller's time zone (BR-T-07, BR-T-15, L-01).</summary>
public static class Today
{
    public static Result<DateOnly> In(string? timeZone, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);

        var zone = Resolve(timeZone);
        if (zone is null)
        {
            return Error.Validation(ErrorCodes.InvalidTimeZone, $"'{timeZone}' is not a known IANA time zone.");
        }

        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone).DateTime);
    }

    private static TimeZoneInfo? Resolve(string? timeZone)
    {
        if (timeZone is null || timeZone == "UTC")
        {
            return TimeZoneInfo.Utc;
        }

        // Only IANA identifiers are accepted, even on Windows where Windows IDs would also resolve.
        var isIana = TimeZoneInfo.TryConvertIanaIdToWindowsId(timeZone, out _);
        return isIana && TimeZoneInfo.TryFindSystemTimeZoneById(timeZone, out var zone) ? zone : null;
    }
}
