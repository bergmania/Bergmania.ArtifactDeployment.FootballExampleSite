using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Extensions;

namespace FootballClub.Features.Privacy;

public sealed class PrivacyComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        // Last, so a page an editor makes on the same address wins.
        builder.ContentFinders().Append<PrivacyPageContentFinder>();
    }
}
