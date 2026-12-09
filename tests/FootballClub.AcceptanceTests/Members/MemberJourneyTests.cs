using FootballClub.AcceptanceTests.Infrastructure;
using Microsoft.Playwright;

namespace FootballClub.AcceptanceTests.Members;

public sealed class MemberJourneyTests : SitePageTest
{
    // Creating a member hashes the password and signs in, which can take several seconds on a site that just booted.
    private static readonly PageWaitForURLOptions SlowServerRoundTrip = new() { Timeout = 30_000 };

    /// <summary>
    /// A wrong password must reach the server (the form is not blocked client side) and keep the visitor out.
    /// </summary>
    [Test]
    public async Task Login_WrongPassword_PostsAndStaysLoggedOut()
    {
        await Page.GotoAsync("/log-ind/");
        await Page.Locator("#loginModel_Username").FillAsync($"nobody-{Guid.NewGuid():N}@example.test");
        await Page.Locator("#loginModel_Password").FillAsync("Not-the-password-1!");

        IResponse response = await Page.RunAndWaitForResponseAsync(
            () => Page.Locator(".fc-panel form [type=submit]").ClickAsync(),
            r => r.Request.Method == "POST");

        await Assert.That(response.Status).IsLessThan(500);
        await Expect(Page.Locator("#loginModel_Username")).ToBeVisibleAsync();
        await Expect(Page.Locator(".fc-utility form button")).ToHaveCountAsync(0);
    }

    [Test]
    [SkipUnlessWritesAllowed]
    public async Task RegisterLogoutLogin_NewMember_ReachesMembersArea()
    {
        string email = $"acceptance-{Guid.NewGuid():N}@example.test";
        string password = $"Acc-{Guid.NewGuid():N}!9";

        await Page.GotoAsync("/bliv-medlem/");
        await Page.Locator("#registerModel_Name").FillAsync("Acceptance Test");
        await Page.Locator("#registerModel_Email").FillAsync(email);
        await Page.Locator("#registerModel_Password").FillAsync(password);
        await Page.Locator("#registerModel_ConfirmPassword").FillAsync(password);
        await Page.Locator(".fc-panel form [type=submit]").ClickAsync();
        await Page.WaitForURLAsync(new System.Text.RegularExpressions.Regex("/medlemsomraade/$"), SlowServerRoundTrip);
        await Expect(Page.Locator(".fc-notice")).ToBeVisibleAsync();

        await Page.Locator(".fc-utility form button").ClickAsync();
        await Expect(Page.Locator(".fc-utility form button")).ToHaveCountAsync(0);

        await Page.GotoAsync("/medlemsomraade/");
        await Page.Locator("#loginModel_Username").FillAsync(email);
        await Page.Locator("#loginModel_Password").FillAsync(password);
        await Page.Locator(".fc-panel form [type=submit]").ClickAsync();

        await Page.WaitForURLAsync(new System.Text.RegularExpressions.Regex("/medlemsomraade/$"), SlowServerRoundTrip);
        await Expect(Page.Locator(".fc-notice")).ToBeVisibleAsync();
    }
}
