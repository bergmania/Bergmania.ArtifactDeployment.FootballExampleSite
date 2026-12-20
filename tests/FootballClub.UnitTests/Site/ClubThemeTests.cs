using FootballClub.Features.Site;

namespace FootballClub.UnitTests.Site;

public sealed class ClubThemeTests
{
    [Test]
    [Arguments("#000000", "#ffffff", 21.0)]
    [Arguments("#ffffff", "#ffffff", 1.0)]
    [Arguments("#767676", "#ffffff", 4.54)]
    public async Task Contrast_KnownPairs_MatchesWcag(string a, string b, double expected)
    {
        await Assert.That(ClubTheme.Contrast(a, b)).IsEqualTo(expected).Within(0.01);
    }

    [Test]
    public async Task Contrast_SwappedColours_IsTheSame()
    {
        await Assert.That(ClubTheme.Contrast("#16794c", "#f6f3ec")).IsEqualTo(ClubTheme.Contrast("#f6f3ec", "#16794c"));
    }

    [Test]
    [Arguments("#ffd400")]
    [Arguments("#ff5a3c")]
    [Arguments("#7fdbff")]
    [Arguments("#16794c")]
    public async Task DarkenUntilReadable_AnyClubColour_ReachesAaContrastForChalkText(string colour)
    {
        string darkened = ClubTheme.DarkenUntilReadable(colour, "#f6f3ec");

        await Assert.That(ClubTheme.Contrast("#f6f3ec", darkened)).IsGreaterThanOrEqualTo(4.5);
    }

    [Test]
    public async Task DarkenUntilReadable_AlreadyReadable_IsUnchanged()
    {
        await Assert.That(ClubTheme.DarkenUntilReadable("#0b1f33", "#ffffff")).IsEqualTo("#0b1f33");
    }

    [Test]
    [Arguments("#ffd400")]
    [Arguments("#0b1f33")]
    [Arguments("#ff5a3c")]
    public async Task TextOn_AnyBackground_PicksTheMoreReadableText(string background)
    {
        string text = ClubTheme.TextOn(background);
        string other = text == "#ffffff" ? "#0b1f33" : "#ffffff";

        await Assert.That(ClubTheme.Contrast(text, background)).IsGreaterThanOrEqualTo(ClubTheme.Contrast(other, background));
    }
}
