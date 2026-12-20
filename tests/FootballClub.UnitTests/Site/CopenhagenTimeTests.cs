using FootballClub.Features.Site;

namespace FootballClub.UnitTests.Site;

/// <summary>Kick-off times are stored without a zone and mean Danish time, summer time included.</summary>
public sealed class CopenhagenTimeTests
{
    [Test]
    public async Task InCopenhagen_Winter_IsUtcPlusOne()
    {
        await Assert.That(SiteExtensions.InCopenhagen(new DateTime(2026, 1, 15, 19, 0, 0)).Offset).IsEqualTo(TimeSpan.FromHours(1));
    }

    [Test]
    public async Task InCopenhagen_Summer_IsUtcPlusTwo()
    {
        await Assert.That(SiteExtensions.InCopenhagen(new DateTime(2026, 7, 15, 19, 0, 0)).Offset).IsEqualTo(TimeSpan.FromHours(2));
    }

    [Test]
    public async Task InCopenhagen_AroundTheSpringChange_SwitchesOffset()
    {
        // Denmark moves to summer time at 02:00 on the last Sunday of March (29 March 2026).
        DateTimeOffset before = SiteExtensions.InCopenhagen(new DateTime(2026, 3, 29, 1, 30, 0));
        DateTimeOffset after = SiteExtensions.InCopenhagen(new DateTime(2026, 3, 29, 3, 30, 0));

        await Assert.That(before.Offset).IsEqualTo(TimeSpan.FromHours(1));
        await Assert.That(after.Offset).IsEqualTo(TimeSpan.FromHours(2));
        await Assert.That(after - before).IsEqualTo(TimeSpan.FromHours(1));
    }

    [Test]
    public async Task InCopenhagen_UtcKind_KeepsTheClockTime()
    {
        DateTimeOffset kickOff = SiteExtensions.InCopenhagen(new DateTime(2026, 1, 15, 19, 0, 0, DateTimeKind.Utc));

        await Assert.That(kickOff.Hour).IsEqualTo(19);
    }
}
