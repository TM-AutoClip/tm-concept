using Avalonia.Input.Platform;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Videos;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Startup;
using TMConcept.Desktop.Videos;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IVideoLastResult" />
public sealed class VideoLastResultViewModel(IVideoFiles files, IWindowHost host, IActivityLog activity, IAppText text, ILogger<VideoLastResultViewModel> logger)
    : VideoLastResultViewModelBase
{
    /// <inheritdoc />
    public override async Task ShowAttributionAsync(VideoRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        try
        {
            var credit = await files.AttributionAsync(record).ConfigureAwait(true);
            Attribution = credit;
            if (credit.Length > 0)
            {
                activity.Add(ActivityLevel.Warning, text.Format("video.attribution.log", record.Title, credit),
                    text.Format("video.attribution.log", ActivityPlaceholders.Title, credit));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            logger.LogWarning(ex, "The asset record of the made video could not be read");
            Attribution = string.Empty;
        }
    }

    /// <inheritdoc />
    protected override async Task CopyAsync(string credit)
    {
        if (host.Active?.Clipboard is { } clipboard)
        {
            await clipboard.SetTextAsync(credit).ConfigureAwait(true);
        }
        else
        {
            logger.LogWarning("No window to copy the attribution to the clipboard from");
        }
    }
}
