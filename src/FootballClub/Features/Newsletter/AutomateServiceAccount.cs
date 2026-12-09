using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Membership;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace FootballClub.Features.Newsletter;

/// <summary>
/// Umbraco Automate runs a workspace's automations as an API user. Users aren't synced by uSync, so this makes
/// sure the account exists (with a fixed key the synced workspace points at) on every environment.
/// Its only group grants the Forms section, which the "Form Submitted" trigger requires.
/// The account has no client credentials, so nobody can sign in with it.
/// </summary>
internal sealed class AutomateServiceAccount(
    IUserService userService,
    IUserGroupService userGroupService,
    IShortStringHelper shortStringHelper,
    IRuntimeState runtimeState,
    ILogger<AutomateServiceAccount> logger) : INotificationAsyncHandler<UmbracoApplicationStartingNotification>
{
    public static readonly Guid Key = new("6f1e2a8b-3c4d-4e5f-8a6b-7c8d9e0f1a2b");
    private static readonly Guid GroupKey = new("3a7c1e9d-5b2f-4c8e-9d1a-6e4f2b8c0a7d");
    private const string FormsSection = "forms";

    public async Task HandleAsync(UmbracoApplicationStartingNotification notification, CancellationToken cancellationToken)
    {
        if (runtimeState.Level == RuntimeLevel.Run)
        {
            await EnsureAsync();
        }
    }

    public async Task EnsureAsync()
    {
        IUserGroup group = await EnsureGroupAsync();

        IUser? user = await userService.GetAsync(Key);
        if (user is null)
        {
            var result = await userService.CreateAsync(Constants.Security.SuperUserKey, new UserCreateModel
            {
                Id = Key,
                Kind = UserKind.Api,
                Name = "Automate service account",
                UserName = "automate-service@footballclub.local",
                Email = "automate-service@footballclub.local",
                UserGroupKeys = new HashSet<Guid> { group.Key },
            });

            if (!result.Success)
            {
                throw new InvalidOperationException($"Could not create the Automate service account: {result.Status}");
            }

            logger.LogInformation("Created the Automate service account");
            return;
        }

        // Keep the account in exactly its own group.
        if (user.Groups.Count() != 1 || user.Groups.Single().Key != group.Key)
        {
            foreach (IReadOnlyUserGroup existing in user.Groups.ToArray())
            {
                user.RemoveGroup(existing.Alias);
            }

            user.AddGroup(group.ToReadOnlyGroup());
            userService.Save(user);
        }
    }

    private async Task<IUserGroup> EnsureGroupAsync()
    {
        if (await userGroupService.GetAsync(GroupKey) is { } existing)
        {
            return existing;
        }

        var group = new UserGroup(shortStringHelper)
        {
            Key = GroupKey,
            Alias = "automateService",
            Name = "Automate service",
            Icon = "icon-axis-rotation",
        };
        group.AddAllowedSection(FormsSection);

        var result = await userGroupService.CreateAsync(group, Constants.Security.SuperUserKey);
        if (!result.Success)
        {
            throw new InvalidOperationException($"Could not create the Automate service user group: {result.Status}");
        }

        return result.Result;
    }
}
