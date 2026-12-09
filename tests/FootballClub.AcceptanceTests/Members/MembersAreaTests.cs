using System.Net;
using FootballClub.AcceptanceTests.Infrastructure;

namespace FootballClub.AcceptanceTests.Members;

public sealed class MembersAreaTests
{
    [Test]
    public async Task Get_MembersArea_Anonymous_ShowsLoginForm(CancellationToken cancellationToken)
    {
        (HttpResponseMessage response, string body) = await Http.GetAsync("/medlemsomraade/", cancellationToken);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(body).Contains("id=\"loginModel_Username\"");
        await Assert.That(body).DoesNotContain("class=\"fc-notice\"");
    }

    /// <summary>
    /// Regression: a required bool made Forms' client validation block every login with "Remember me" unchecked.
    /// </summary>
    [Test]
    public async Task Get_LoginPage_RememberMeIsNotClientValidated(CancellationToken cancellationToken)
    {
        (_, string body) = await Http.GetAsync("/log-ind/", cancellationToken);
        string input = body[body.IndexOf("id=\"loginModel_RememberMe\"", StringComparison.Ordinal)..];
        string tag = body[..body.IndexOf("id=\"loginModel_RememberMe\"", StringComparison.Ordinal)];
        tag = tag[tag.LastIndexOf('<')..] + input[..input.IndexOf('>')];

        await Assert.That(tag).Contains("data-val=\"false\"");
    }
}
