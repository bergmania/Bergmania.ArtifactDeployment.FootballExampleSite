using System.Text.RegularExpressions;
using FootballClub.AcceptanceTests.Infrastructure;
using Microsoft.Playwright;

namespace FootballClub.AcceptanceTests.Members;

/// <summary>Honeypots keep form bots out, and a wrong password can only lock an account for a short while.</summary>
public sealed class SpamProtectionTests : SitePageTest
{
    private static readonly PageWaitForURLOptions SlowServerRoundTrip = new() { Timeout = 30_000 };

    [Test]
    public async Task Open_SignUpAndContact_HoneypotsAreHiddenFromPeople()
    {
        await Page.GotoAsync("/bliv-medlem/");
        await Expect(Page.Locator("#registerModel_Website")).ToBeHiddenAsync();
        await Expect(Page.Locator("#registerModel_Website")).ToHaveAttributeAsync("tabindex", "-1");

        await Page.GotoAsync("/kontakt/");
        await Expect(Page.Locator(".umbraco-forms-hidden input")).ToHaveCountAsync(1);
        await Expect(Page.Locator(".umbraco-forms-hidden input")).ToBeHiddenAsync();
    }

    [Test]
    [SkipUnlessWritesAllowed]
    public async Task Register_HoneypotFilledIn_CreatesNoAccount()
    {
        string email = $"acceptance-{Guid.NewGuid():N}@example.test";
        string password = $"Acc-{Guid.NewGuid():N}!9";

        await Page.GotoAsync("/bliv-medlem/");
        await Page.Locator("#registerModel_Name").FillAsync("Acceptance Bot");
        await Page.Locator("#registerModel_Email").FillAsync(email);
        await Page.Locator("#registerModel_Password").FillAsync(password);
        await Page.Locator("#registerModel_ConfirmPassword").FillAsync(password);
        await Page.Locator("#registerModel_Website").EvaluateAsync("input => input.value = 'https://spam.example.test'");
        await Page.RunAndWaitForResponseAsync(
            () => Page.Locator(".fc-panel form [type=submit]").ClickAsync(),
            r => r.Request.Method == "POST",
            new() { Timeout = 30_000 });
        await Expect(Page.Locator(".fc-utility form button")).ToHaveCountAsync(0);

        await Page.GotoAsync("/log-ind/");
        await Page.Locator("#loginModel_Username").FillAsync(email);
        await Page.Locator("#loginModel_Password").FillAsync(password);
        await Page.Locator(".fc-panel form [type=submit]").ClickAsync();

        await Expect(Page.Locator("#loginModel_Username")).ToBeVisibleAsync();
        await Expect(Page.Locator(".fc-utility form button")).ToHaveCountAsync(0);
    }

    /// <summary>Five wrong passwords lock the account, so the right one is refused too until the lockout ends.</summary>
    [Test]
    [SkipUnlessWritesAllowed]
    public async Task Login_FiveWrongPasswords_LocksTheAccount()
    {
        string email = $"acceptance-{Guid.NewGuid():N}@example.test";
        string password = $"Acc-{Guid.NewGuid():N}!9";

        await Page.GotoAsync("/bliv-medlem/");
        await Page.Locator("#registerModel_Name").FillAsync("Acceptance Test");
        await Page.Locator("#registerModel_Email").FillAsync(email);
        await Page.Locator("#registerModel_Password").FillAsync(password);
        await Page.Locator("#registerModel_ConfirmPassword").FillAsync(password);
        await Page.Locator(".fc-panel form [type=submit]").ClickAsync();
        await Page.WaitForURLAsync(new Regex("/medlemsomraade/$"), SlowServerRoundTrip);
        await Page.Context.ClearCookiesAsync();

        await Page.GotoAsync("/log-ind/");
        for (int attempt = 0; attempt < 6; attempt++)
        {
            await LogInAsync(email, attempt < 5 ? "Not-the-password-1!" : password);
        }

        await Expect(Page.Locator("#loginModel_Username")).ToBeVisibleAsync();
        await Expect(Page.Locator(".fc-utility form button")).ToHaveCountAsync(0);
    }

    /// <summary>Submits the login form on the current page and waits for the form to come back.</summary>
    private async Task LogInAsync(string email, string password)
    {
        ILocator passwordField = Page.Locator("#loginModel_Password");
        await Page.Locator("#loginModel_Username").FillAsync(email);
        await passwordField.FillAsync(password);
        await Page.Locator(".fc-panel form [type=submit]").ClickAsync();

        // A refused login renders the form again with the password cleared. Waiting for that, not for a load
        // event, keeps the next attempt from cutting into this one's navigation.
        await Expect(passwordField).ToHaveValueAsync(string.Empty, new() { Timeout = 30_000 });
    }
}
