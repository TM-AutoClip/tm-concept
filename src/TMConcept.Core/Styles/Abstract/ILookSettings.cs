namespace TMConcept.Core.Styles;

/// <summary>
/// The look of a video (S1, 28 Nov 2026): drawing style, motion and finishing layer as the profile chose them on the video page
/// (<see cref="VideoLook"/>), with the style the model chose for this video when the profile left it to the AI (<see cref="RunLook"/>).
/// </summary>
public interface ILookSettings
{
    /// <summary>The drawing style in effect: the preset the model chose for this video, else the profile's choice (<see cref="DrawStyle.Auto"/> = still open).</summary>
    DrawStyle DrawStyle { get; }

    /// <summary>The model's own short description of the style when no preset fitted; empty otherwise.</summary>
    string ChosenStyle { get; }

    /// <summary>How much things move.</summary>
    MotionIntensity Motion { get; }

    /// <summary>The style's finishing layer.</summary>
    bool Finish { get; }
}
