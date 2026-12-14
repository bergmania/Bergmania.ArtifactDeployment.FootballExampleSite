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
/// so an editor in the group sees and edits only their own club. Its media start node is the root media folder
/// with the club's name, when there is one. Free uSync doesn't carry user groups, so this keeps them in code.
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

        Dictionary<string, int> mediaFolders = RootMediaFolders();
        int created = 0;
        foreach (IContent club in contentService.GetRootContent().Where(IsClub))
        {
            if (await EnsureAsync(club, template, mediaFolders))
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
            await EnsureAsync(club, template, RootMediaFolders());
        }
    }

    private Dictionary<string, int> RootMediaFolders() =>
        mediaService.GetRootMedia()
            .Where(m => !m.Trashed && m.ContentType.Alias == Constants.Conventions.MediaTypes.Folder && m.Name is not null)
            .GroupBy(m => m.Name!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.Ordinal);

    private static bool IsClub(IContent content) =>
        content.ParentId == Constants.System.Root && content.ContentType.Alias == Home.ModelTypeAlias && !content.Trashed;

    private static string DisplayName(IContent club) =>
        club.AvailableCultures
            .Select(culture => club.GetValue<string>("siteName", culture))
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))
        ?? club.Name
        ?? club.Key.ToString();

    /// <summary>Returns true when the group was created or changed.</summary>
    private async Task<bool> EnsureAsync(IContent club, IUserGroup template, Dictionary<string, int> mediaFolders)
    {
        string alias = AliasFor(club.Key);
        string name = $"{DisplayName(club)} editors";
        IUserGroup? group = await userGroupService.GetAsync(alias);
        // Keep a media start node someone set by hand when the club has no folder of its own.
        int? startMediaId = club.Name is not null && mediaFolders.TryGetValue(club.Name, out int folderId)
            ? folderId
            : group?.StartMediaId;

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
