using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Members;

/// <summary>
/// Makes sure every members' area page is restricted to its own club's member group, with the club's login page
/// as both the login and the no-access page (a signed-in member of another club gets the offer to join there).
/// uSync does not carry public access rules or member groups, so this keeps them in code and works on any environment.
/// </summary>
internal sealed class MembersAreaProtector(
    IContentService contentService,
    IContentTypeService contentTypeService,
    ClubMemberGroups clubMemberGroups,
    IPublicAccessService publicAccessService,
    ILogger<MembersAreaProtector> logger)
{
    private const int PageSize = 100;

    /// <summary>Protects every members' page; unpublishes any that can't be protected.</summary>
    public async Task ProtectAllAsync()
    {
        IContentType? membersType = contentTypeService.Get(MembersPage.ModelTypeAlias);
        if (membersType is null)
        {
            return;
        }

        long total;
        long pageIndex = 0;
        do
        {
            IContent[] pages = contentService.GetPagedOfType(membersType.Id, pageIndex++, PageSize, out total, null).ToArray();
            foreach (IContent page in pages.Where(p => !p.Trashed))
            {
                if (!await TryProtectAsync(page) && page.Published)
                {
                    contentService.Unpublish(page);
                    logger.LogError("Unpublished members page {Key} because it could not be protected", page.Key);
                }
            }
        }
        while (pageIndex * PageSize < total);
    }

    /// <summary>Returns true when the page is protected for its club (already or now).</summary>
    public async Task<bool> TryProtectAsync(IContent membersPage)
    {
        IContent? home = membersPage.HasIdentity
            ? contentService.GetAncestors(membersPage).FirstOrDefault(c => c.ContentType.Alias == Home.ModelTypeAlias)
            : null;
        IContent? loginPage = FindLoginPage(home);
        if (home is null || loginPage is null)
        {
            logger.LogWarning("Members page {Key} has no login page on its home node, so it can't be protected", membersPage.Key);
            return false;
        }

        IMemberGroup group = await clubMemberGroups.EnsureAsync(home.Key, home.Name ?? home.Key.ToString());
        PublicAccessEntry? existing = publicAccessService.GetEntryForContent(membersPage);
        if (existing is not null && existing.ProtectedNodeId == membersPage.Id && IsOnlyFor(existing, group.Name!, loginPage.Id))
        {
            return true;
        }

        var entry = new PublicAccessEntrySlim
        {
            ContentId = membersPage.Key,
            MemberGroupNames = [group.Name!],
            MemberUserNames = [],
            LoginPageId = loginPage.Key,
            ErrorPageId = loginPage.Key,
        };

        // An inherited rule from an ancestor is not this page's own, so it gets one of its own.
        bool update = existing is not null && existing.ProtectedNodeId == membersPage.Id;
        var result = update ? await publicAccessService.UpdateAsync(entry) : await publicAccessService.CreateAsync(entry);
        if (!result.Success)
        {
            logger.LogWarning("Could not protect members page {Key}: {Status}", membersPage.Key, result.Status);
            return false;
        }

        logger.LogInformation("Restricted members page {Key} to {Group}", membersPage.Key, group.Name);
        return true;
    }

    private static bool IsOnlyFor(PublicAccessEntry entry, string groupName, int loginPageId) =>
        entry.LoginNodeId == loginPageId
        && entry.NoAccessNodeId == loginPageId
        && entry.Rules.Select(r => (r.RuleType, r.RuleValue)).SequenceEqual([(Constants.Conventions.PublicAccess.MemberRoleRuleType, groupName)]);

    private IContent? FindLoginPage(IContent? home)
    {
        string? value = home?.GetValue<string>("loginPage");
        return value is not null && UdiParser.TryParse(value, out GuidUdi? udi) ? contentService.GetById(udi.Guid) : null;
    }
}
