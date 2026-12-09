using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.Common.Filters;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Cms.Web.Website.Controllers;
using Umbraco.Cms.Web.Website.Models;

namespace FootballClub.Features.Members;

/// <summary>
/// Front-end registration. Works like Umbraco's UmbRegisterController, but also puts the new member in the
/// club member group. The group is only given here, at creation, so removing it later in the backoffice sticks.
/// </summary>
public sealed class ClubRegisterController : SurfaceController
{
    private const string MemberTypeAlias = "Member";

    private readonly IMemberManager _memberManager;
    private readonly IMemberSignInManager _memberSignInManager;

    public ClubRegisterController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        IMemberSignInManager memberSignInManager)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _memberSignInManager = memberSignInManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ValidateUmbracoFormRouteString]
    public async Task<IActionResult> HandleRegister([Bind(Prefix = "registerModel")] RegisterModel model, string? redirectUrl)
    {
        if (!ModelState.IsValid)
        {
            return CurrentUmbracoPage();
        }

        MemberIdentityUser member = MemberIdentityUser.CreateNew(model.Email, model.Email, MemberTypeAlias, isApproved: true, model.Name);
        IdentityResult created = await _memberManager.CreateAsync(member, model.Password);
        if (!created.Succeeded)
        {
            foreach (IdentityError error in created.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return CurrentUmbracoPage();
        }

        IdentityResult grouped = await _memberManager.AddToRolesAsync(member, [MembersAreaProtector.MemberGroupName]);
        if (!grouped.Succeeded)
        {
            throw new InvalidOperationException($"Could not add new member {member.Key} to {MembersAreaProtector.MemberGroupName}");
        }

        await _memberSignInManager.SignInAsync(member, isPersistent: false);

        return redirectUrl is not null && Url.IsLocalUrl(redirectUrl)
            ? LocalRedirect(redirectUrl)
            : RedirectToCurrentUmbracoPage();
    }
}
