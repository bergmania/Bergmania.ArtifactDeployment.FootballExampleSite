using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace FootballClub.Features.MediaFiles;

/// <summary>
/// uSync carries media items but not their files. The files are committed under wwwroot/media and ship with
/// the artifact; on Umbraco Cloud media lives in blob storage, so this copies any file that's missing there.
/// A file that already exists is replaced only when it is byte for byte a file an earlier version shipped
/// (listed in replaceable-media.sha256), so a file an editor uploaded or changed is never touched.
/// Locally the media file system is wwwroot/media itself, so nothing happens.
/// </summary>
internal sealed class CommittedMediaFilesSync(
    MediaFileManager mediaFileManager,
    IWebHostEnvironment webHostEnvironment,
    IRuntimeState runtimeState,
    ILogger<CommittedMediaFilesSync> logger) : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        string root = Path.Combine(webHostEnvironment.WebRootPath, "media");
        if (runtimeState.Level != RuntimeLevel.Run || !Directory.Exists(root))
        {
            return;
        }

        ILookup<string, string> replaceable = ReplaceableMedia.Load();
        IFileSystem fileSystem = mediaFileManager.FileSystem;
        int copied = 0;
        int replaced = 0;
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/');
            bool exists = fileSystem.FileExists(relativePath);
            if (exists && !await IsReplaceableAsync(fileSystem, relativePath, file, replaceable, cancellationToken))
            {
                continue;
            }

            await using FileStream stream = File.OpenRead(file);
            fileSystem.AddFile(relativePath, stream, overrideIfExists: exists);
            if (exists)
            {
                replaced++;
            }
            else
            {
                copied++;
            }
        }

        if (copied > 0 || replaced > 0)
        {
            logger.LogInformation("Media file sync copied {Copied} and replaced {Replaced} committed media files", copied, replaced);
        }
    }

    private static async Task<bool> IsReplaceableAsync(
        IFileSystem fileSystem,
        string relativePath,
        string committedFile,
        ILookup<string, string> replaceable,
        CancellationToken cancellationToken)
    {
        if (!replaceable.Contains(relativePath))
        {
            return false;
        }

        string existing;
        await using (Stream stream = fileSystem.OpenFile(relativePath))
        {
            existing = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, cancellationToken));
        }

        if (!replaceable[relativePath].Contains(existing))
        {
            return false;
        }

        await using FileStream committed = File.OpenRead(committedFile);
        string wanted = Convert.ToHexStringLower(await SHA256.HashDataAsync(committed, cancellationToken));
        return wanted != existing;
    }
}
