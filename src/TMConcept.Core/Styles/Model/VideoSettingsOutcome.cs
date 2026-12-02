namespace TMConcept.Core.Styles;

/// <summary>A video's frozen settings, or why there are none (<see cref="IVideoSettingsProvider"/>; S1, 28 Nov 2026).</summary>
/// <param name="Settings">The settings; null when <paramref name="Problem"/> is not <see cref="VideoSettingsProblem.None"/>.</param>
/// <param name="Problem">Why there are none.</param>
public sealed record VideoSettingsOutcome(VideoSettings? Settings, VideoSettingsProblem Problem) : IVideoSettingsOutcome;
