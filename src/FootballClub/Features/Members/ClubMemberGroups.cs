using System.Security.Cryptography;
using System.Text;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Services.OperationStatus;

namespace FootballClub.Features.Members;

/// <summary>
/// One member group per club. A member account works on every club, but only opens the members' area of the
/// clubs whose group it is in. The group's key is derived from the club's home key, so it survives renaming the
/// club or the group, and every environment finds the same group without uSync.
/// </summary>
public sealed class ClubMemberGroups(IMemberGroupService memberGroupService, IMemberManager memberManager)
{
    public static Guid GroupKeyFor(Guid homeKey)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes($"football-club-member-group:{homeKey:D}"));
        hash[7] = (byte)((hash[7] & 0x0F) | 0x30);
        hash[8] = (byte)((hash[8] & 0x3F) | 0x80);
        return new Guid(hash);
    }

    public Task<IMemberGroup?> FindAsync(Guid homeKey) => memberGroupService.GetAsync(GroupKeyFor(homeKey));

    /// <summary>Returns the club's group, creating it the first time.</summary>
    public async Task<IMemberGroup> EnsureAsync(Guid homeKey, string clubName)
    {
        Guid key = GroupKeyFor(homeKey);
        if (await memberGroupService.GetAsync(key) is { } existing)
        {
            return existing;
        }

        string name = $"{clubName} members";
        Attempt<IMemberGroup?, MemberGroupOperationStatus> created = await memberGroupService.CreateAsync(new MemberGroup { Key = key, Name = name });
        if (created.Status == MemberGroupOperationStatus.DuplicateName)
        {
            // Two clubs with the same name: tell them apart by key.
            created = await memberGroupService.CreateAsync(new MemberGroup { Key = key, Name = $"{name} ({homeKey.ToString("N")[..8]})" });
        }

        // Another request may have created it in the meantime.
        return created.Result ?? await memberGroupService.GetAsync(key)
            ?? throw new InvalidOperationException($"Could not create the member group for club {homeKey}: {created.Status}");
    }

    /// <summary>True when the signed-in member is in the club's group.</summary>
    public async Task<bool> IsCurrentMemberInClubAsync(Guid homeKey) =>
        memberManager.IsLoggedIn()
        && await FindAsync(homeKey) is { Name: { } groupName }
        && await memberManager.IsMemberAuthorizedAsync(allowGroups: [groupName]);
}
