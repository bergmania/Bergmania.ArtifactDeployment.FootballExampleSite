using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Clubs;

/// <summary>
/// Gives every club (a root "home" node) its own backoffice user group whose content start node is that club,
/// so an editor in the group sees and edits only their own club. Its media start node is the club's own root
/// media folder, found by a key derived from the club's key (see <see cref="ClubMediaFolder"/>), never by name,
/// and it's only filled in while the group has none: content saves never move it, so editors can't reach another
/// club's media by renaming nodes. Free uSync doesn't carry user groups, so this keeps them in code.
/// Permissions and sections are copied from the built-in Editors group.
/// </summary>
internal sealed class ClubEditorGroups(
    IContentService contentService,
    IMediaService mediaService,
    IUserGroupService userGroupService,
    IShortStringHelper shortStringHelper,
    ILogger<ClubEditorGroups> logger)
{
    private const string TemplateGroupAlias = "editor";

    public static string AliasFor(Guid clubKey) => $"clubEditors{clubKey:N}";

    public async Task EnsureForAllClubsAsync()
    {
        IUserGroup? template = await userGroupService.GetAsync(TemplateGroupAlias);
        if (template is null)
        {
            logger.LogWarning("The {Alias} group is missing, so no club editor groups were created", TemplateGroupAlias);
            return;
        }

        int created = 0;
        foreach (IContent club in contentService.GetRootContent().Where(IsClub))
        {
            if (await EnsureAsync(club, template))
            {
                created++;
            }
        }

        if (created > 0)
        {
            logger.LogInformation("Created or updated {Count} club editor groups", created);
        }
    }

    public async Task EnsureForClubAsync(IContent club)
    {
        if (IsClub(club) && await userGroupService.GetAsync(TemplateGroupAlias) is { } template)
        {
            await EnsureAsync(club, template);
        }
    }

    private int? OwnMediaFolderId(IContent club) =>
        mediaService.GetById(ClubMediaFolder.KeyFor(club.Key)) is { Trashed: false } folder
        && folder.ParentId == Constants.System.Root
        && folder.ContentType.Alias == Constants.Conventions.MediaTypes.Folder
            ? folder.Id
            : null;

    private static bool IsClub(IContent content) =>
        content.ParentId == Constants.System.Root && content.ContentType.Alias == Home.ModelTypeAlias && !content.Trashed;

    private static string DisplayName(IContent club) =>
        club.AvailableCultures
            .Select(culture => club.GetValue<string>("siteName", culture))
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
        ?? club.Name
        ?? club.Key.ToString();

    /// <summary>Returns true when the group was created or changed.</summary>
    private async Task<bool> EnsureAsync(IContent club, IUserGroup template)
    {
        string alias = AliasFor(club.Key);
        string name = $"{DisplayName(club)} editors";
        IUserGroup? group = await userGroupService.GetAsync(alias);
        // Once set, the media start node only changes by an administrator's hand.
        int? startMediaId = group?.StartMediaId ?? OwnMediaFolderId(club);

        if (group is null)
        {
            group = new UserGroup(shortStringHelper)
            {
                Alias = alias,
                Name = name,
                Icon = "icon-users",
                StartContentId = club.Id,
                StartMediaId = startMediaId,
                Permissions = new HashSet<string>(template.Permissions),
                HasAccessToAllLanguages = true,
            };
            foreach (string section in template.AllowedSections)
            {
                group.AddAllowedSection(section);
            }

            var created = await userGroupService.CreateAsync(group, Constants.Security.SuperUserKey);
            if (!created.Success)
            {
                logger.LogWarning("Could not create editor group for club {Key}: {Status}", club.Key, created.Status);
                return false;
            }

            return true;
        }

        if (group.StartContentId == club.Id && group.StartMediaId == startMediaId && group.Name == name)
        {
            return false;
        }

        group.StartContentId = club.Id;
        group.StartMediaId = startMediaId;
        group.Name = name;
        var updated = await userGroupService.UpdateAsync(group, Constants.Security.SuperUserKey);
        if (!updated.Success)
        {
            logger.LogWarning("Could not update editor group for club {Key}: {Status}", club.Key, updated.Status);
            return false;
        }

        return true;
    }
}
