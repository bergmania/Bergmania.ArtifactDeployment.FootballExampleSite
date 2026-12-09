using FootballClub.AcceptanceTests.Infrastructure;
using Microsoft.Playwright;

namespace FootballClub.AcceptanceTests.Browser;

public sealed class NavigationTests : SitePageTest
{
    public override BrowserNewContextOptions ContextOptions(TestContext testContext)
    {
        BrowserNewContextOptions options = base.ContextOptions(testContext);
        options.ViewportSize = new ViewportSize { Width = 375, Height = 812 };
        options.IsMobile = true;
        options.HasTouch = true;
        return options;
    }

    [Test]
    public async Task ToggleMenu_OnMobile_OpensAndClosesNavigation()
    {
        await Page.GotoAsync("/");
        ILocator toggle = Page.Locator("[data-menu-toggle]");
        ILocator nav = Page.Locator("#fc-nav");

        await Expect(nav).ToBeHiddenAsync();
        await toggle.ClickAsync();
        await Expect(nav).ToBeVisibleAsync();
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "true");

        await Page.Keyboard.PressAsync("Escape");
        await Expect(nav).ToBeHiddenAsync();
    }

    [Test]
    public async Task OpenSubPage_Menu_MarksSectionActive()
    {
        await Page.GotoAsync("/holdet/");
        string? playerUrl = await Page.Locator(".fc-players a.fc-player").First.GetAttributeAsync("href");
        await Page.GotoAsync(playerUrl!);

        await Page.Locator("[data-menu-toggle]").ClickAsync();
        await Expect(Page.Locator(".fc-menu .is-active > a")).ToHaveAttributeAsync("href", "/holdet/");
        await Expect(Page.Locator(".fc-menu a[aria-current=\"page\"]")).ToHaveCountAsync(0);
    }

    [Test]
    public async Task SwitchLanguage_FromDanish_OpensEnglishVersion()
    {
        await Page.GotoAsync("/holdet/");

        await Page.Locator(".fc-utility a[hreflang=\"en-US\"]").ClickAsync();

        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("/en/team/$"));
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", "en");
    }
}
