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
        // The image has no size until it loads, and on a fresh site (CI's first run) ImageSharp resizes it to
        // 1600 px on this very request, which can take longer than the default five seconds.
        await Expect(image).ToBeVisibleAsync(new() { Timeout = 30_000 });
        await Assert.That(await image.EvaluateAsync<int>("i => i.naturalWidth")).IsGreaterThan(0);
        await Assert.That(FailedRequests).IsEmpty();
    }
}
