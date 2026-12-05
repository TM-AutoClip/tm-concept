namespace TMConcept.Core.Styles;

/// <summary>
/// The one place a video's settings come from (S1, 28 Nov 2026, B2 of the code layout report): a video that starts, the page's preview
/// (estimate, checklist, model preparation) and a new version of a made video all read them here, so the same choices always give the same
/// <see cref="VideoSettings"/>. Built from every <see cref="IVideoChoiceSource"/> of DI.
/// </summary>
public interface IVideoSettingsProvider
{
    /// <summary>
    /// The settings a video starts with: every choice of its profile in its own direction (<paramref name="scope"/>, plan 0.1.92: a mixed
    /// night queue makes each video with its direction's template, look and music) as it is stored now, frozen.
    /// </summary>
    Task<VideoSettingsOutcome> ForRunAsync(Profiles.ChoiceScope scope, CancellationToken cancellationToken);

    /// <summary>The settings as the page shows them now (before they are saved; the same as <see cref="ForRunAsync"/> once they are).</summary>
    VideoSettingsOutcome Preview();

    /// <summary>
    /// What a made video was made with (a new version, a fixed version and the version editor read it here and only here): its engine,
    /// models and subtitles, and its frozen settings (<see cref="Videos.VideoOptions.Settings"/>, null for a video made before templates). A
    /// fresh copy each time; a record that cannot be read is logged as a warning and reads as the defaults.
    /// </summary>
    Videos.VideoOptions ForVersion(Videos.VideoRecord record);
}
