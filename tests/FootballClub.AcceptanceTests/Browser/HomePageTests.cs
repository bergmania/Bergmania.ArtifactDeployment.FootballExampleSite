using FootballClub.AcceptanceTests.Infrastructure;
using Microsoft.Playwright;

namespace FootballClub.AcceptanceTests.Browser;

public sealed class HomePageTests : SitePageTest
{
    [Test]
    public async Task Open_Home_LoadsWithoutErrors()
    {
        await Page.GotoAsync("/", new() { WaitUntil = WaitUntilState.NetworkIdle });

        await Expect(Page.Locator(".fc-header")).ToBeVisibleAsync();
        await Assert.That(ConsoleErrors).IsEmpty();
        await Assert.That(FailedRequests).IsEmpty();
    }

    [Test]
    public async Task ClickNext_HeroCarousel_MovesToNextSlide()
    {
        await Page.GotoAsync("/");
        ILocator track = Page.Locator(".fc-hero .fc-carousel__track");

        await Page.Locator(".fc-hero [data-next]").ClickAsync();

        await Expect(Page.Locator(".fc-hero .fc-carousel__dots button").Nth(1)).ToHaveAttributeAsync("aria-current", "true");
        await Assert.That(await track.EvaluateAsync<double>("t => t.scrollLeft")).IsGreaterThan(0);
    }

    [Test]
    public async Task Open_Home_CountdownShowsNumbers()
    {
        await Page.GotoAsync("/");
        ILocator days = Page.Locator("[data-countdown] [data-unit=\"days\"] strong");

        await Expect(days).Not.ToHaveTextAsync("--");
        await Expect(days).ToHaveTextAsync(new System.Text.RegularExpressions.Regex(@"^\d{2,}$"));
    }

    [Test]
    public async Task ClickPlay_Video_OpensDialogWithEmbed()
    {
        await Page.GotoAsync("/");

        await Page.Locator(".fc-play").ClickAsync();

        ILocator dialog = Page.Locator("dialog[data-dialog]");
        await Expect(dialog).ToBeVisibleAsync();
        await Expect(dialog.Locator("iframe")).ToHaveAttributeAsync("src", new System.Text.RegularExpressions.Regex("^https://(www\\.youtube-nocookie\\.com|player\\.vimeo\\.com)/"));

        await dialog.Locator("[data-dialog-close]").ClickAsync();
        await Expect(dialog).ToBeHiddenAsync();
    }
}
