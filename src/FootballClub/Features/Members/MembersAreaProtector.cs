using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Members;

/// <summary>
/// Makes sure every members' area page is restricted to the club member group.
/// uSync does not carry public access rules or member groups, so this keeps them in code and works on any environment.
/// </summary>
internal sealed class MembersAreaProtector(
    IContentService contentService,
    IContentTypeService contentTypeService,
    IMemberGroupService memberGroupService,
    IPublicAccessService publicAccessService,
    ILogger<MembersAreaProtector> logger)
{
    public const string MemberGroupName = "Club Members";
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

    /// <summary>Returns true when the page is protected (already or now).</summary>
    public async Task<bool> TryProtectAsync(IContent membersPage)
    {
        await EnsureMemberGroupAsync();

        if (membersPage.HasIdentity && publicAccessService.IsProtected(membersPage).Success)
        {
            return true;
        }

        Guid? loginPageKey = FindLoginPageKey(membersPage);
        if (loginPageKey is null || !membersPage.HasIdentity)
        {
            logger.LogWarning("Members page {Key} has no login page on its home node, so it can't be protected", membersPage.Key);
            return false;
        }

        var result = await publicAccessService.CreateAsync(new PublicAccessEntrySlim
        {
            ContentId = membersPage.Key,
            MemberGroupNames = [MemberGroupName],
            MemberUserNames = [],
            LoginPageId = loginPageKey.Value,
            ErrorPageId = loginPageKey.Value,
        });

        if (!result.Success)
        {
            logger.LogWarning("Could not protect members page {Key}: {Status}", membersPage.Key, result.Status);
            return false;
        }

        logger.LogInformation("Restricted members page {Key} to {Group}", membersPage.Key, MemberGroupName);
        return true;
    }

    private async Task EnsureMemberGroupAsync()
    {
        if (await memberGroupService.GetByNameAsync(MemberGroupName) is null)
        {
            await memberGroupService.CreateAsync(new MemberGroup { Name = MemberGroupName });
        }
    }

    private Guid? FindLoginPageKey(IContent membersPage)
    {
        IContent? home = membersPage.HasIdentity
            ? contentService.GetAncestors(membersPage).FirstOrDefault(c => c.ContentType.Alias == Home.ModelTypeAlias)
            : null;
        string? value = home?.GetValue<string>("loginPage");
        return value is not null && UdiParser.TryParse(value, out GuidUdi? udi) ? udi.Guid : null;
    }
}
