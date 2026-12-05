namespace TMConcept.Core.Styles;

/// <summary>
/// One choice that changes a video (S1, 28 Nov 2026: the template, the look, the music and reference): it puts its part into a
/// <see cref="VideoSettingsBuilder"/>, either as it is stored for a profile (when a video starts) or as it is shown now (the page's preview,
/// estimate and checklist). Every source comes from DI (<see cref="IVideoSettingsProvider"/> asks them all, in <see cref="Order"/>); a new
/// choice is a new source, never a new branch in the page.
/// </summary>
public interface IVideoChoiceSource
{
    /// <summary>The order the sources are asked in (the template first: later parts may read it).</summary>
    int Order { get; }

    /// <summary>
    /// Puts the profile's stored choice of <paramref name="scope"/>'s direction into <paramref name="builder"/> (a video that starts reads this,
    /// in its own direction: plan 0.1.92).
    /// </summary>
    Task ReadAsync(Profiles.ChoiceScope scope, VideoSettingsBuilder builder, CancellationToken cancellationToken);

    /// <summary>Puts the choice as it is shown now into <paramref name="builder"/> (the preview; the same as the stored one once saved).</summary>
    void ApplyCurrent(VideoSettingsBuilder builder);
}
