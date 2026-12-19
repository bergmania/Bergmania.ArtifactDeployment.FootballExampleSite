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
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Cms.Web.Website.Controllers;
using Umbraco.Cms.Web.Website.Models;
using FootballClub.Features.Site;
using Umbraco.Cms.Web.Common.PublishedModels;

namespace FootballClub.Features.Members;

/// <summary>
/// Front-end registration. Works like Umbraco's UmbRegisterController, but also puts the new member in the group of
/// the club it registered on. An account works on every club; another club only opens its members' area after the
/// member confirms joining it (<see cref="ClubMembershipController"/>).
/// </summary>
public sealed class ClubRegisterController : SurfaceController
{
    private const string MemberTypeAlias = "Member";

    private readonly IMemberManager _memberManager;
    private readonly IMemberSignInManager _memberSignInManager;
    private readonly ClubMemberGroups _clubMemberGroups;
    private readonly MembershipTexts _texts;

    public ClubRegisterController(
        IUmbracoContextAccessor umbracoContextAccessor,
        IUmbracoDatabaseFactory databaseFactory,
        ServiceContext services,
        AppCaches appCaches,
        IProfilingLogger profilingLogger,
        IPublishedUrlProvider publishedUrlProvider,
        IMemberManager memberManager,
        IMemberSignInManager memberSignInManager,
        ClubMemberGroups clubMemberGroups,
        MembershipTexts texts)
        : base(umbracoContextAccessor, databaseFactory, services, appCaches, profilingLogger, publishedUrlProvider)
    {
        _memberManager = memberManager;
        _memberSignInManager = memberSignInManager;
        _clubMemberGroups = clubMemberGroups;
        _texts = texts;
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

        if (CurrentPage is not { } page)
        {
            return NotFound();
        }

        // The account may already exist from another club: send the visitor to log in and join instead.
        if (await _memberManager.FindByEmailAsync(model.Email) is not null)
        {
            ModelState.AddModelError(string.Empty, _texts.Get(MembershipTexts.AlreadyRegistered));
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

        Home home = page.Home();
        IMemberGroup group = await _clubMemberGroups.EnsureAsync(home.Key, home.Name);
        IdentityResult grouped = await _memberManager.AddToRolesAsync(member, [group.Name!]);
        if (!grouped.Succeeded)
        {
            throw new InvalidOperationException($"Could not add new member {member.Key} to {group.Name}");
        }

        await _memberSignInManager.SignInAsync(member, isPersistent: false);

        return redirectUrl is not null && Url.IsLocalUrl(redirectUrl)
            ? LocalRedirect(redirectUrl)
            : RedirectToCurrentUmbracoPage();
    }
}
