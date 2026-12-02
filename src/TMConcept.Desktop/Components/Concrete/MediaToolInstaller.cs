using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Components;
using TMConcept.Core.Music;

namespace TMConcept.Desktop.Components;

/// <summary>
/// The installs the music choices start themselves (S3, B8; they were delegates of a services bag): the ready music library and the reference
/// measure's tools, each in one confirmation of the app's install flow.
/// </summary>
public sealed class MediaToolInstaller(IComponentInstallFlow installs, IMusicLibrary library, IActivityLog activity, ILogger<MediaToolInstaller> logger)
    : IMusicLibraryInstaller, IReferenceToolsInstaller
{
    /// <inheritdoc />
    public async Task<bool> InstallAsync()
    {
        await InstallAsync([ComponentCodes.MusicLibrary], "install.purpose.music", "the music library").ConfigureAwait(true);
        return library.Ready;
    }

    /// <inheritdoc />
    public Task<bool> EnsureAsync(bool address) =>
        InstallAsync(address ? [ComponentCodes.Ffmpeg, ComponentCodes.VideoDownloader] : [ComponentCodes.Ffmpeg], "install.purpose.reference",
            "the reference measure's tools");

    /// <summary>One confirmation of the app's install flow; a reason for not installing goes to the log and the activity panel.</summary>
    private async Task<bool> InstallAsync(IReadOnlyCollection<string> codes, string purposeKey, string what)
    {
        var outcome = await installs.EnsureAsync(codes, purposeKey, null, CancellationToken.None).ConfigureAwait(true);
        if (!outcome.Ready && outcome.Reason.Length > 0)
        {
            logger.LogInformation("{What} not installed: {Reason}", what, outcome.Reason);
            activity.Add(ActivityLevel.Warning, outcome.Reason);
        }

        return outcome.Ready;
    }
}
