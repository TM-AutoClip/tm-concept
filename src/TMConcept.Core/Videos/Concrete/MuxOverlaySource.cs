using Microsoft.Extensions.Logging;
using TMConcept.Core.Media;
using TMConcept.Core.Paths;
using TMConcept.Core.Render;
using TMConcept.Core.Styles;
using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Videos;

/// <summary>
/// What the mux draws over the video (0.1.88, big classes 3: moved unchanged out of <see cref="VideoAssembler"/>). A video without a template:
/// the subtitles in the old look when they are on (exactly as before). With one: <see cref="StyleOverlay"/> (subtitles, progress bar, closing
/// card) with the template's font next to it, and the channel photo on the card. A closing whose language has no sentences is skipped with a
/// warning. With readable text, what each subtitle needs over the rendered video behind it is measured (<see cref="ITextBackdrop"/>).
/// </summary>
public sealed class MuxOverlaySource(IMediaTools media, IAppPaths paths, IStyleResolver styles, IStyleOverlay overlay, ITextBackdrop backdrop,
    IVideoFontFiles fonts, ILogger<MuxOverlaySource> logger) : IMuxOverlaySource
{
    /// <summary>The name of the channel photo copied into a work folder (its extension follows).</summary>
    public const string PhotoFile = "channel-photo";

    /// <summary>The overlay file's name in the work folder.</summary>
    private const string AssFile = "subtitles.ass";

    /// <inheritdoc />
    public async Task<MuxOverlay> OverlayAsync(VersionSave save, IReadOnlyList<SubtitleCue> cues, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(save);
        ArgumentNullException.ThrowIfNull(cues);
        var input = save.Input;
        var style = save.Options.Settings;
        if (style is null)
        {
            if (!save.Options.Subtitles || cues.Count == 0)
            {
                return MuxOverlay.None;
            }

            await File.WriteAllTextAsync(Path.Combine(save.Work, AssFile), SubtitleBuilder.Ass(cues, input.Width, input.Height, input.Theme), cancellationToken)
                .ConfigureAwait(false);
            return new MuxOverlay(AssFile);
        }

        if (styles.FontMissing(style))
        {
            logger.LogWarning("The template's font is not installed on this computer; the video uses the default font ({Font})",
                styles.Font(style, input.Language).Family);
        }

        if (styles.ClosingMissing(style, input.Language))
        {
            logger.LogWarning("The template's closing has no sentences in the video's language ({Language}); the video ends without it", input.Language);
        }

        var closing = styles.Closing(style, input.Language);
        var photo = closing is { Screen: true } ? PlacePhoto(save.Profile, save.Work) : null;
        var needs = style.ReadableText && style.Subtitles && cues.Count > 0
            ? await SubtitleNeedsAsync(save.Render.Request.Output, cues, input, styles.Palette(style).Text, cancellationToken).ConfigureAwait(false)
            : null;
        var drawn = overlay.Build(input.Width, input.Height, input.DurationSeconds, cues, style, input.Language, closing, save.Profile.Name, photo is not null,
            needs);
        if (drawn.Ass is null)
        {
            return MuxOverlay.None;
        }

        await File.WriteAllTextAsync(Path.Combine(save.Work, AssFile), drawn.Ass, cancellationToken).ConfigureAwait(false);
        fonts.CopyTo(styles.Font(style, input.Language), Path.Combine(save.Work, VideoFontFiles.Folder));
        var card = drawn.Card;
        return new MuxOverlay(AssFile, VideoFontFiles.Folder, photo is not null && card is not null
            ? new MuxPhoto(photo, card.PhotoX, card.PhotoY, card.PhotoSize, card.StartSeconds, card.EndSeconds, StyleLayout.EndCardFadeSeconds, input.Fps)
            : null);
    }

    /// <summary>
    /// The profile's channel photo copied into the work folder (its name there), or <c>null</c> when the profile has none. A photo whose file
    /// is gone (or lies outside the library) is logged and the card is drawn without it.
    /// </summary>
    private string? PlacePhoto(Profiles.Profile profile, string work)
    {
        if (string.IsNullOrWhiteSpace(profile.ChannelPhoto))
        {
            return null;
        }

        string source;
        try
        {
            source = LibraryPaths.Resolve(paths.LibraryDirectory, profile.ChannelPhoto);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "The channel photo's path is outside the library folder; the closing card is drawn without it");
            return null;
        }

        if (!File.Exists(source))
        {
            logger.LogWarning("The channel photo file is missing; the closing card is drawn without it");
            return null;
        }

        var name = PhotoFile + Path.GetExtension(source).ToLowerInvariant();
        File.Copy(source, Path.Combine(work, name), overwrite: true);
        return name;
    }

    /// <summary>
    /// What each subtitle needs over the rendered video behind it: a frame at the middle of each subtitle (at most
    /// <see cref="TextBackdrop.MaxSamples"/>) is read under the subtitles' place and measured against the text colour. A frame that cannot be
    /// read leaves its subtitles to their neighbours; when ffmpeg cannot read the video at all, the cause is logged and every subtitle keeps
    /// the normal readable edge (the video is still made).
    /// </summary>
    private async Task<IReadOnlyList<TextBackdropNeed>?> SubtitleNeedsAsync(string video, IReadOnlyList<SubtitleCue> cues, RenderInput input,
        string textColour, CancellationToken cancellationToken)
    {
        var indexes = backdrop.SampleIndexes(cues.Count);
        IReadOnlyList<FramePixels?> frames;
        try
        {
            frames = await media.SampleAsync(video, indexes.Select(i => (cues[i].StartMs + cues[i].EndMs) / 2).ToList(),
                backdrop.SubtitleRegion(input.Width, input.Height), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "The video behind the subtitles could not be measured; they keep the normal readable outline");
            return null;
        }

        var sampled = new Dictionary<int, TextBackdropNeed>();
        for (var i = 0; i < indexes.Count && i < frames.Count; i++)
        {
            if (frames[i] is { } frame)
            {
                sampled[indexes[i]] = backdrop.Need(backdrop.Measure(frame, textColour));
            }
        }

        var needs = backdrop.Spread(cues.Count, sampled);
        logger.LogInformation("Subtitles over the video: {Plain} plain, {Stronger} with a stronger outline, {Backdrop} with a backdrop ({Sampled} of {Count} measured)",
            needs.Count(n => n == TextBackdropNeed.Plain), needs.Count(n => n == TextBackdropNeed.Stronger), needs.Count(n => n == TextBackdropNeed.Backdrop),
            sampled.Count, cues.Count);
        return needs;
    }
}
