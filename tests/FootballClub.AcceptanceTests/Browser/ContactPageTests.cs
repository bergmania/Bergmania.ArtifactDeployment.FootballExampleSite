using System.Text.Json;
using FootballClub.AcceptanceTests.Infrastructure;
using Microsoft.Playwright;

namespace FootballClub.AcceptanceTests.Browser;

public sealed class ContactPageTests : SitePageTest
{
    [Test]
    public async Task Open_Contact_ShowsMapAndForm()
    {
        await Page.GotoAsync("/kontakt/", new() { WaitUntil = WaitUntilState.NetworkIdle });

        await Expect(Page.Locator(".fc-map .leaflet-container")).ToBeVisibleAsync();
        await Expect(Page.Locator(".fc-map .leaflet-tile-loaded").First).ToBeVisibleAsync();
        await Expect(Page.Locator(".fc-panel .fc-form form")).ToBeVisibleAsync();
        await Assert.That(ConsoleErrors).IsEmpty();
    }

    [Test]
    public async Task SubmitEmpty_ContactForm_ShowsValidationWithoutPosting()
    {
        await Page.GotoAsync("/kontakt/");
        bool posted = false;
        Page.Request += (_, request) => posted |= request.Method == "POST";

        await Page.Locator(".fc-panel .fc-form [type=submit]").ClickAsync();

        await Expect(Page.Locator(".fc-panel .field-validation-error").First).ToBeVisibleAsync();
        await Assert.That(posted).IsFalse();
    }

    [Test]
    [SkipUnlessWritesAllowed]
    public async Task Submit_ContactForm_ShowsThankYou()
    {
        await Page.GotoAsync("/kontakt/");
        ILocator form = Page.Locator(".fc-panel .fc-form");

        await form.GetByPlaceholder("Navn").FillAsync("Acceptance Test");
        await form.GetByPlaceholder("E-mail").FillAsync($"acceptance-{Guid.NewGuid():N}@example.test");
        await form.GetByPlaceholder("Besked").FillAsync("Sent by the automated acceptance tests.");
        await form.Locator(".dataconsent input[type=checkbox]").CheckAsync();
        await form.Locator("[type=submit]").ClickAsync();

        await Expect(form.Locator(".umbraco-forms-submitmessage")).ToBeVisibleAsync();
    }

    /// <summary>The contact automation finds the club the form was sent on and emails it the entry.</summary>
    [Test]
    [SkipUnlessWritesAllowed]
    [SkipUnlessMailpit]
    public async Task Submit_ContactForm_EmailsTheClub()
    {
        string marker = Guid.NewGuid().ToString("N");
        await Page.GotoAsync("/kontakt/");
        ILocator form = Page.Locator(".fc-panel .fc-form");
        await form.GetByPlaceholder("Navn").FillAsync($"Acceptance {marker}");
        await form.GetByPlaceholder("E-mail").FillAsync($"acceptance-{marker}@example.test");
        await form.GetByPlaceholder("Besked").FillAsync("Sent by the automated acceptance tests.");
        await form.Locator(".dataconsent input[type=checkbox]").CheckAsync();
        await form.Locator("[type=submit]").ClickAsync();
        await Expect(form.Locator(".umbraco-forms-submitmessage")).ToBeVisibleAsync();

        JsonElement message = await Mailpit.WaitForMessageAsync(marker, TimeSpan.FromSeconds(90));

        await Assert.That(message.GetProperty("Subject").GetString()).Contains(marker);
        await Assert.That(message.GetProperty("To").GetArrayLength()).IsGreaterThan(0);
        await Assert.That(message.GetProperty("ReplyTo")[0].GetProperty("Address").GetString()).IsEqualTo($"acceptance-{marker}@example.test");
        await Assert.That(await Mailpit.TextAsync(message.GetProperty("ID").GetString()!)).Contains("Havnebyen FC");
    }
}
