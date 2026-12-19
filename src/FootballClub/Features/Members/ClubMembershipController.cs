using FootballClub.Features.Site;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Cms.Web.Website.Controllers;

namespace FootballClub.Features.Members;

/// <summary>
/// Lets a signed-in member join the club whose page they are on. Only the signed-in member is added, and only to
/// the club the page belongs to, so the post carries no member or club of its own.
/// </summary>
public sealed class ClubMembershipController : SurfaceController
{
    private readonly IMemberManager _memberManager;
    private readonly ClubMemberGroups _clubMemberGroups;

    public ClubMembershipController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        ClubMemberGroups clubMemberGroups)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _clubMemberGroups = clubMemberGroups;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleJoin(string? redirectUrl)
    {
        if (CurrentPage is not { } page || await _memberManager.GetCurrentMemberAsync() is not { } member)
        {
            return RedirectToCurrentUmbracoPage();
        }

        Home home = page.Home();
        IMemberGroup group = await _clubMemberGroups.EnsureAsync(home.Key, home.Name);
        if (!(await _memberManager.GetRolesAsync(member)).Contains(group.Name!))
        {
            IdentityResult joined = await _memberManager.AddToRolesAsync(member, [group.Name!]);
            if (!joined.Succeeded)
            {
                throw new InvalidOperationException($"Could not add member {member.Key} to {group.Name}");
            }
        }

        return redirectUrl is not null && Url.IsLocalUrl(redirectUrl)
            ? LocalRedirect(redirectUrl)
            : RedirectToCurrentUmbracoUrl();
    }
}
