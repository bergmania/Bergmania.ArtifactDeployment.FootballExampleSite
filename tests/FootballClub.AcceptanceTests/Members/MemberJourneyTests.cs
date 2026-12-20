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

    /// <summary>
    /// An account works on every club, but another club's members' area only opens after the member joins it.
    /// </summary>
    [Test]
    [SkipUnlessWritesAllowed]
    [SkipUnlessClubSiteSet]
    public async Task LoginOnOtherClub_MemberOfOneClub_MustJoinBeforeMembersArea()
    {
        (string email, string password) = await RegisterAsync();
        Uri otherMembersArea = new(TestSettings.ClubUrl!, "/medlemsomraade/");

        await Page.GotoAsync(otherMembersArea.ToString());
        await Page.Locator("#loginModel_Username").FillAsync(email);
        await Page.Locator("#loginModel_Password").FillAsync(password);

        // Wait for the login post itself, so a slow sign-in under load isn't mistaken for a missing join panel, and a
        // failed one says what the page showed instead.
        IResponse login = await Page.RunAndWaitForResponseAsync(
            () => Page.Locator(".fc-panel form [type=submit]").ClickAsync(),
            r => r.Request.Method == "POST",
            new() { Timeout = 60_000 });
        await Assert.That(login.Status).IsLessThan(400);
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        try
        {
            await Expect(Page.Locator("[data-join-club]")).ToBeVisibleAsync(new() { Timeout = 30_000 });
        }
        catch (PlaywrightException e)
        {
            string shown = await Page.Locator("main").InnerTextAsync();
            throw new InvalidOperationException(
                $"No join panel at {Page.Url} after the login post answered {login.Status}. The page showed: {shown[..Math.Min(shown.Length, 400)]}", e);
        }

        await Expect(Page.Locator(".fc-notice")).ToHaveCountAsync(0);

        await Page.Locator("[data-join-club] [type=submit]").ClickAsync();

        await Page.WaitForURLAsync(otherMembersArea.ToString(), SlowServerRoundTrip);
        await Expect(Page.Locator(".fc-notice")).ToBeVisibleAsync();
    }

    [Test]
    [SkipUnlessWritesAllowed]
    [SkipUnlessClubSiteSet]
    public async Task Register_EmailFromOtherClub_AsksToLogInInstead()
    {
        (string email, string password) = await RegisterAsync();

        await Page.GotoAsync(new Uri(TestSettings.ClubUrl!, "/bliv-medlem/").ToString());
        await Page.Locator("#registerModel_Name").FillAsync("Acceptance Test");
        await Page.Locator("#registerModel_Email").FillAsync(email);
        await Page.Locator("#registerModel_Password").FillAsync(password);
        await Page.Locator("#registerModel_ConfirmPassword").FillAsync(password);
        await Page.Locator(".fc-panel form [type=submit]").ClickAsync();

        await Expect(Page.Locator(".fc-validation").First).ToContainTextAsync("Log ind");
        await Expect(Page.Locator(".fc-utility form button")).ToHaveCountAsync(0);
    }

    /// <summary>Registers a new member on the club under SITE_URL and waits for its members' area.</summary>
    private async Task<(string Email, string Password)> RegisterAsync()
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

        return (email, password);
    }
}
