using Umbraco.Automate.Core.Settings;

namespace FootballClub.Features.FormEmails;

/// <summary>Settings for <see cref="GetClubForFormEntryAction"/>, bound to the Forms trigger.</summary>
public sealed class GetClubForFormEntrySettings
{
    [Field(Label = "Form ID", Description = "Usually ${ trigger.formId }.", SupportsBindings = true, BindingMustResolve = true)]
    public string? FormId { get; set; }

    [Field(Label = "Entry ID", Description = "Usually ${ trigger.recordUniqueId }.", SupportsBindings = true, BindingMustResolve = true)]
    public string? RecordUniqueId { get; set; }
}
