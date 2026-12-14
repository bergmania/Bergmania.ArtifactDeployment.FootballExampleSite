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
/// media folder, found by a key derived from the club's key (see <see cref="ClubMediaFolder"/>), never by a name
/// an editor can change. A missing folder is created with that key (a later uSync import updates the same
/// folder). The key is predictable, so a folder with it is only trusted at the media root, where only
/// administrators can create folders: a trashed or moved one is never moved back, since an editor could have
/// placed it.
/// Access fails closed: a group's media start node is never left empty, because an empty one means the whole
/// media library, in the Media section and in every media picker. When the folder can't be used, no group is
/// created and an existing one is pointed at the club's own "(locked)" folder at the media root, keeping its members and
/// sections so access comes back by itself once an administrator fixes the club's folder. Only if that folder
/// can't be used either does the group lose its sections. Updates only ever narrow access: a media start node an
/// administrator set inside the club's folder is kept, and sections are never added back.
/// Free uSync doesn't carry user groups, so this keeps them in code.
/// Permissions and sections are copied from the built-in Editors group when a group is created.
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
    /// key belongs to something that isn't a folder at the media root (trashed, moved or another type), or the
    /// folder can't be saved.
    /// </summary>
    private IMedia? EnsureOwnMediaFolder(IContent club)
    {
        Guid key = ClubMediaFolder.KeyFor(club.Key);
        IMedia? folder = mediaService.GetById(key);
        if (folder is null)
        {
            folder = mediaService.CreateMedia(DisplayName(club), Constants.System.Root, Constants.Conventions.MediaTypes.Folder);
            folder.Key = key;
            if (!mediaService.Save(folder, Constants.Security.SuperUserId).Success)
            {
                logger.LogError("Could not create the media folder for club {Key}", club.Key);
                return null;
            }

            logger.LogInformation("Created media folder {FolderKey} for club {Key}", key, club.Key);
            return folder;
        }

        if (folder.Trashed || folder.ParentId != Constants.System.Root
            || folder.ContentType.Alias != Constants.Conventions.MediaTypes.Folder)
        {
            logger.LogError(
                "The media item {FolderKey} for club {Key} is trashed, outside the media root or not a folder; its editors get no media access to it until an administrator fixes it",
                key,
                club.Key);
            return null;
        }

        return folder;
    }

    /// <summary>
    /// The club's fallback folder while its own folder can't be used, created at the media root when missing.
    /// Its key is predictable too, so like a club folder it's only trusted at the media root, where only
    /// administrators create folders.
    /// </summary>
    private int? LockedFolderId(IContent club)
    {
        Guid key = ClubMediaFolder.LockedKeyFor(club.Key);
        IMedia? folder = mediaService.GetById(key);
        if (folder is null)
        {
            folder = mediaService.CreateMedia($"{DisplayName(club)} (locked)", Constants.System.Root, Constants.Conventions.MediaTypes.Folder);
            folder.Key = key;
            return mediaService.Save(folder, Constants.Security.SuperUserId).Success ? folder.Id : null;
        }

        return !folder.Trashed && folder.ParentId == Constants.System.Root
            && folder.ContentType.Alias == Constants.Conventions.MediaTypes.Folder
                ? folder.Id
                : null;
    }

    /// <summary>True when the media item with this id is the folder itself or lies inside it.</summary>
    private bool IsInside(int mediaId, IMedia folder) =>
        mediaId == folder.Id
        || mediaService.GetById(mediaId) is { Trashed: false } media
        && media.Path.Split(',').Contains(folder.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));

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
        IMedia? folder = EnsureOwnMediaFolder(club);
        IUserGroup? group = await userGroupService.GetAsync(alias);

        if (group is null)
        {
            if (folder is null)
            {
                logger.LogError("No editor group was created for club {Key} because it has no usable media folder", club.Key);
                return false;
            }

            group = new UserGroup(shortStringHelper)
            {
                Alias = alias,
                Name = name,
                Icon = "icon-users",
                StartContentId = club.Id,
                StartMediaId = folder.Id,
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

        bool changed = false;
        if (group.StartContentId != club.Id)
        {
            group.StartContentId = club.Id;
            changed = true;
        }

        if (group.Name != name)
        {
            group.Name = name;
            changed = true;
        }

        if (folder is not null)
        {
            if (group.StartMediaId is not { } current || !IsInside(current, folder))
            {
                group.StartMediaId = folder.Id;
                changed = true;
            }
        }
        else if (LockedFolderId(club) is { } locked)
        {
            if (group.StartMediaId != locked)
            {
                group.StartMediaId = locked;
                changed = true;
                logger.LogError("Locked the editor group of club {Key} to an empty media folder until its own folder is fixed", club.Key);
            }
        }
        else
        {
            // Last resort: nothing safe to point the media start node at, so the group gets no sections.
            foreach (string section in group.AllowedSections.ToArray())
            {
                group.RemoveAllowedSection(section);
                changed = true;
            }

            if (changed)
            {
                logger.LogError("Removed every section from the editor group of club {Key}: no usable media folder", club.Key);
            }
        }

        if (!changed)
        {
            return false;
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
