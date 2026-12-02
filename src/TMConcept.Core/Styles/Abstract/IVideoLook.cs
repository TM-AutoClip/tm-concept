namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="VideoLook"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoLook
{
    /// <summary>The drawing style (<see cref="DrawStyles"/>); <see cref="DrawStyle.Auto"/> = the model chooses one that fits each video.</summary>
    DrawStyle DrawStyle { get; }

    /// <summary>How much things move.</summary>
    MotionIntensity Motion { get; }

    /// <summary>The style's finishing layer (paper tooth, grain, vignette, glow, shadow, boil; the app's drawer only). On by default.</summary>
    bool Finish { get; }
}
