using FootballClub.AcceptanceTests.Infrastructure;
using Microsoft.Playwright;

namespace FootballClub.AcceptanceTests.Browser;

/// <summary>
/// The footer's newsletter form is fetched when the footer comes into view, so the page itself can be output cached.
/// </summary>
public sealed class NewsletterTests : SitePageTest
{
    [Test]
    public async Task ScrollToFooter_NewsletterForm_LoadsAndValidatesWithoutPosting()
    {
        await Page.GotoAsync("/nyheder/");
        bool posted = false;
        Page.Request += (_, request) => posted |= request.Method == "POST";

        ILocator form = Page.Locator(".fc-footer [data-lazy-form][data-ready] form");
        await Page.Locator(".fc-footer").ScrollIntoViewIfNeededAsync();
        await Expect(form).ToBeVisibleAsync();
        await form.Locator("[type=submit]").ClickAsync();

        await Expect(form.Locator(".field-validation-error").First).ToBeVisibleAsync();
        await Assert.That(posted).IsFalse();
        await Assert.That(ConsoleErrors).IsEmpty();
    }

    [Test]
    [SkipUnlessWritesAllowed]
    public async Task Submit_NewsletterForm_ShowsThankYouOnTheSamePage()
    {
        await Page.GotoAsync("/nyheder/");
        ILocator holder = Page.Locator(".fc-footer [data-lazy-form][data-ready]");
        await Page.Locator(".fc-footer").ScrollIntoViewIfNeededAsync();
        await Expect(holder.Locator("form")).ToBeVisibleAsync();

        await holder.GetByPlaceholder("Din e-mailadresse").FillAsync($"acceptance-{Guid.NewGuid():N}@example.test");
        await holder.Locator(".dataconsent input[type=checkbox]").CheckAsync();
        await holder.Locator("[type=submit]").ClickAsync();

        // The form posts to the page with #fc-newsletter, so the browser scrolls back down and the message loads.
        await Expect(holder.Locator(".umbraco-forms-submitmessage")).ToBeInViewportAsync();
        await Assert.That(new Uri(Page.Url).AbsolutePath).IsEqualTo("/nyheder/");
    }
}
