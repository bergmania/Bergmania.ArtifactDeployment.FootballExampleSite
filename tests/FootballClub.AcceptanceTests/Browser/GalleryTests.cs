using FootballClub.AcceptanceTests.Infrastructure;
using Microsoft.Playwright;

namespace FootballClub.AcceptanceTests.Browser;

public sealed class GalleryTests : SitePageTest
{
    [Test]
    public async Task ClickImage_Gallery_OpensLightbox()
    {
        await Page.GotoAsync("/galleri/", new() { WaitUntil = WaitUntilState.NetworkIdle });

        await Page.Locator(".fc-gallery [data-lightbox]").First.ClickAsync();

        ILocator image = Page.Locator("dialog[data-dialog] img");
        await Expect(image).ToBeVisibleAsync();
        await Assert.That(await image.EvaluateAsync<int>("i => i.naturalWidth")).IsGreaterThan(0);
        await Assert.That(FailedRequests).IsEmpty();
    }
}
