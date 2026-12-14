using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Routing;
using Umbraco.Extensions;

namespace FootballClub.Features.SetupGuide;

public sealed class SetupGuideComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder) =>
        builder.ContentFinders().Insert<NoClubContentFinder>();
}
