using FootballClub.Features.Matches;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.Changes;
using Umbraco.Cms.Core.Services.Navigation;
using Umbraco.Cms.Core.Sync;

namespace FootballClub.UnitTests.Matches;

/// <summary>A fixtures page's schedule is read once and read again only after one of its matches changes.</summary>
public sealed class MatchScheduleInvalidatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.FromHours(1));

    private readonly Guid _fixturesKey = Guid.NewGuid();
    private readonly Guid _matchKey = Guid.NewGuid();
    private readonly Guid _otherParentKey = Guid.NewGuid();
    private readonly Guid _otherMatchKey = Guid.NewGuid();
    private readonly MatchSchedule _schedule;
    private readonly MatchScheduleInvalidator _invalidator;
    private readonly IPublishedContent _fixtures;
    private int _reads;

    public MatchScheduleInvalidatorTests()
    {
        IContentService contentService = Fake<IContentService>.Create((method, args) =>
        {
            if (method.Name != nameof(IContentService.GetPagedChildren))
            {
                return null;
            }

            _reads++;
            args[3] = 0L;
            return Array.Empty<IContent>();
        });
        _schedule = new MatchSchedule(
            contentService,
            Fake<IPublishedContentCache>.Create((_, _) => null),
            Fake<IVariationContextAccessor>.Create((_, _) => null),
            Options.Create(new MatchOptions()));

        IDocumentNavigationQueryService navigation = Fake<IDocumentNavigationQueryService>.Create((method, args) =>
        {
            if (method.Name != nameof(IDocumentNavigationQueryService.TryGetParentKey))
            {
                return null;
            }

            Guid? parent = (Guid)args[0]! == _matchKey ? _fixturesKey : (Guid)args[0]! == _otherMatchKey ? _otherParentKey : null;
            args[1] = parent;
            return parent is not null;
        });
        _invalidator = new MatchScheduleInvalidator(_schedule, navigation);
        _fixtures = Fake<IPublishedContent>.Create((method, _) => method.Name switch
        {
            "get_Key" => _fixturesKey,
            "get_Id" => 1234,
            _ => null,
        });
    }

    private void Query() => _schedule.Upcoming(_fixtures, Now, 0, 1);

    private void Refresh(TreeChangeTypes changes, Guid? key) =>
        _invalidator.Handle(new ContentCacheRefresherNotification(
            new[] { new ContentCacheRefresher.JsonPayload { Id = 1, Key = key, ChangeTypes = changes } },
            MessageType.RefreshByPayload));

    [Test]
    public async Task Upcoming_AskedTwice_ReadsTheDatabaseOnce()
    {
        Query();
        Query();

        await Assert.That(_reads).IsEqualTo(1);
    }

    [Test]
    public async Task Handle_MatchOfThisPageChanged_ReadsAgain()
    {
        Query();

        Refresh(TreeChangeTypes.RefreshNode, _matchKey);
        Query();

        await Assert.That(_reads).IsEqualTo(2);
    }

    [Test]
    public async Task Handle_MatchOfAnotherPageChanged_KeepsThisSchedule()
    {
        Query();

        Refresh(TreeChangeTypes.RefreshNode, _otherMatchKey);
        Query();

        await Assert.That(_reads).IsEqualTo(1);
    }

    [Test]
    [Arguments(TreeChangeTypes.RefreshAll)]
    [Arguments(TreeChangeTypes.RefreshBranch)]
    [Arguments(TreeChangeTypes.Remove)]
    public async Task Handle_TreeWideChange_ReadsEverySchedule(TreeChangeTypes changes)
    {
        Query();

        Refresh(changes, _otherMatchKey);
        Query();

        await Assert.That(_reads).IsEqualTo(2);
    }

    [Test]
    public async Task Handle_UnknownMessage_ReadsEverySchedule()
    {
        Query();

        _invalidator.Handle(new ContentCacheRefresherNotification(new object(), MessageType.RefreshAll));
        Query();

        await Assert.That(_reads).IsEqualTo(2);
    }
}
