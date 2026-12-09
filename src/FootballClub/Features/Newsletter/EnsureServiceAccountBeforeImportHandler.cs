using Umbraco.Cms.Core.Events;
using uSync.BackOffice;

namespace FootballClub.Features.Newsletter;

/// <summary>
/// uSync imports the Automate workspace, which is rejected unless its service account already exists.
/// The first-boot import runs before the application has started, so the account is ensured here.
/// </summary>
internal sealed class EnsureServiceAccountBeforeImportHandler(AutomateServiceAccount serviceAccount)
    : INotificationHandler<uSyncImportStartingNotification>
{
    // uSync raises this notification synchronously.
    public void Handle(uSyncImportStartingNotification notification) =>
        serviceAccount.EnsureAsync().GetAwaiter().GetResult();
}
