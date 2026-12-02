namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="VideoSettingsOutcome"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoSettingsOutcome
{
    /// <summary>The settings; null when <paramref name="Problem"/> is not <see cref="VideoSettingsProblem.None"/>.</summary>
    VideoSettings? Settings { get; }

    /// <summary>Why there are none.</summary>
    VideoSettingsProblem Problem { get; }
}
