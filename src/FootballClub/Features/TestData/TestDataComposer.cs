using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Extensions;

namespace FootballClub.Features.TestData;

public sealed class TestDataComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.Configure<TestDataCleanupOptions>(builder.Config.GetSection(TestDataCleanupOptions.Section));
        builder.Services.AddRecurringBackgroundJob<TestDataCleanupJob>();
    }
}
