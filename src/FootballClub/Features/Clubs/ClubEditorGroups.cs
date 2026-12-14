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
/// so an editor in the group sees and edits only their own club. Its media start node is always the club's own
/// root media folder, found by a key derived from the club's key (see <see cref="ClubMediaFolder"/>), never by a
/// name an editor can change. A missing folder is created with that key, so a later uSync import updates the same
/// folder. Access fails closed: a group without a usable folder loses the Media section, because a group without a
/// media start node would see the whole media library. Free uSync doesn't carry user groups, so this keeps them
/// in code.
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

    /// <summary>
    /// Returns the club's own root media folder, creating it when no item has its key yet. Returns null when the
    /// key belongs to an item that can't serve as the start node (trashed, moved or not a folder).
    /// </summary>
    private int? EnsureOwnMediaFolder(IContent club)
    {
        Guid key = ClubMediaFolder.KeyFor(club.Key);
        IMedia? folder = mediaService.GetById(key);
        if (folder is null)
        {
            folder = mediaService.CreateMedia(DisplayName(club), Constants.System.Root, Constants.Conventions.MediaTypes.Folder);
            folder.Key = key;
            if (!mediaService.Save(folder, Constants.Security.SuperUserId).Success)
            {
                logger.LogWarning("Could not create the media folder for club {Key}", club.Key);
                return null;
            }

            logger.LogInformation("Created media folder {FolderKey} for club {Key}", key, club.Key);
            return folder.Id;
        }

        bool usable = !folder.Trashed
            && folder.ParentId == Constants.System.Root
            && folder.ContentType.Alias == Constants.Conventions.MediaTypes.Folder;
        if (!usable)
        {
            logger.LogWarning(
                "The media folder {FolderKey} for club {Key} is trashed, moved or not a folder, so its editors get no media access",
                key,
                club.Key);
        }

        return usable ? folder.Id : null;
    }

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
        int? startMediaId = EnsureOwnMediaFolder(club);
        string[] sections = template.AllowedSections
            .Where(section => startMediaId is not null || section != Constants.Applications.Media)
            .ToArray();
        IUserGroup? group = await userGroupService.GetAsync(alias);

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
            foreach (string section in sections)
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

        bool hasMedia = group.AllowedSections.Contains(Constants.Applications.Media);
        bool wantsMedia = sections.Contains(Constants.Applications.Media);
        if (group.StartContentId == club.Id && group.StartMediaId == startMediaId && group.Name == name && hasMedia == wantsMedia)
        {
            return false;
        }

        group.StartContentId = club.Id;
        group.StartMediaId = startMediaId;
        group.Name = name;
        if (hasMedia && !wantsMedia)
        {
            group.RemoveAllowedSection(Constants.Applications.Media);
        }
        else if (!hasMedia && wantsMedia)
        {
            group.AddAllowedSection(Constants.Applications.Media);
        }

        var updated = await userGroupService.UpdateAsync(group, Constants.Security.SuperUserKey);
        if (!updated.Success)
        {
            logger.LogWarning("Could not update editor group for club {Key}: {Status}", club.Key, updated.Status);
            return false;
        }

        return true;
    }
}
