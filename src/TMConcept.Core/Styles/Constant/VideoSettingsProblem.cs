namespace TMConcept.Core.Styles;

/// <summary>Why a video's settings could not be made (<see cref="IVideoSettingsProvider"/>; S1, 28 Nov 2026).</summary>
public enum VideoSettingsProblem
{
    /// <summary>The settings are whole.</summary>
    None = 0,

    /// <summary>The profile has no template chosen (nothing is produced until one is).</summary>
    NoTemplate = 1,

    /// <summary>The profile's template was deleted in Settings → Templates.</summary>
    TemplateGone = 2,
}
