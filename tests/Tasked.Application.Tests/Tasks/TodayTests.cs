using Microsoft.Extensions.Time.Testing;
using Tasked.Application.Tasks;
using Tasked.Domain.Common;

namespace Tasked.Application.Tests.Tasks;

/// <summary>L-01, BR-T-07, BR-T-15: "today" is the caller's local date.</summary>
public sealed class TodayTests
{
    // 2026-12-06 02:00 UTC = 2026-12-05 21:00 in New York.
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 6, 2, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Missing_time_zone_uses_UTC() => Today.In(null, _time).Value.ShouldBe(new DateOnly(2026, 12, 6));

    [Fact]
    public void Iana_time_zone_gives_the_local_date() =>
        Today.In("America/New_York", _time).Value.ShouldBe(new DateOnly(2026, 12, 5));

    [Fact]
    public void Zone_ahead_of_UTC_gives_the_local_date() =>
        Today.In("Asia/Tokyo", _time).Value.ShouldBe(new DateOnly(2026, 12, 6));

    [Theory]
    [InlineData("Mars/Olympus_Mons")]
    [InlineData("Eastern Standard Time")]
    [InlineData("")]
    public void BR_T_15_Unknown_time_zone_is_rejected(string zone) =>
        Today.In(zone, _time).Error!.Code.ShouldBe(ErrorCodes.InvalidTimeZone);
}
