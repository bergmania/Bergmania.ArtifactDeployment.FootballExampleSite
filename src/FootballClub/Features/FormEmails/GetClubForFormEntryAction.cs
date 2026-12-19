using FootballClub.Features.Site;
using Umbraco.Automate.Core.Actions;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;
using Umbraco.Forms.Core.Data.Storage;
using Umbraco.Forms.Core.Models;
using Umbraco.Forms.Core.Persistence.Dtos;
using Umbraco.Forms.Core.Services;

namespace FootballClub.Features.FormEmails;

/// <summary>
/// Finds the club a Forms entry was submitted on, from the entry's page on the server, so an automation can mail
/// that club. The recipient never comes from the posted data.
/// </summary>
[Action(Alias, "Get club for form entry")]
public sealed class GetClubForFormEntryAction(
    ActionInfrastructure infrastructure,
    IFormService formService,
    IRecordStorage recordStorage,
    IUmbracoContextFactory umbracoContextFactory)
    : ActionBase<GetClubForFormEntrySettings, ClubForFormEntryOutput>(infrastructure)
{
    public const string Alias = "footballClub.getClubForFormEntry";

    public override Task<ActionResult> ExecuteAsync(ActionContext context, CancellationToken cancellationToken)
    {
        GetClubForFormEntrySettings settings = context.GetSettings<GetClubForFormEntrySettings>();
        if (!Guid.TryParse(settings.FormId, out Guid formId) || !Guid.TryParse(settings.RecordUniqueId, out Guid recordId))
        {
            throw new InvalidOperationException($"Form '{settings.FormId}' and entry '{settings.RecordUniqueId}' must be GUIDs.");
        }

        Form form = formService.Get(formId) ?? throw new InvalidOperationException($"Form {formId} not found.");
        Record record = recordStorage.GetRecordByUniqueId(recordId, form) ?? throw new InvalidOperationException($"Form entry {recordId} not found.");

        using UmbracoContextReference reference = umbracoContextFactory.EnsureUmbracoContext();
        IPublishedContent page = reference.UmbracoContext.Content?.GetById(record.UmbracoPageId)
            ?? throw new InvalidOperationException($"Form entry {recordId} was posted from page {record.UmbracoPageId}, which isn't published.");
        Home home = page.Home();

        // Runs outside a request, so read culture-variant values in the culture the entry was posted in.
        string? culture = record.Culture is { Length: > 0 } posted ? posted : home.Cultures.Keys.FirstOrDefault();
        string clubName = home.Value<string>("siteName", culture) is { Length: > 0 } siteName ? siteName : home.Name(culture) ?? home.Key.ToString();

        // A club without an email fails the run, so the missing address shows in the automation's run log.
        if (string.IsNullOrWhiteSpace(home.Email))
        {
            throw new InvalidOperationException($"{clubName} has no email on its home page, so there is no one to send the entry to.");
        }

        context.LogInfo($"Form entry {recordId} belongs to {clubName}.");
        return Task.FromResult(Success(new ClubForFormEntryOutput { ClubKey = home.Key.ToString(), ClubName = clubName, Email = home.Email }));
    }
}
