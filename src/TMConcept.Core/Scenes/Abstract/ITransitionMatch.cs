namespace TMConcept.Core.Scenes;

/// <summary>The read side of <see cref="TransitionMatch"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ITransitionMatch
{
    /// <summary>See <see cref="TransitionMatch.Transition"/>.</summary>
    ITransition Transition { get; }

    /// <summary>See <see cref="TransitionMatch.Direction"/>.</summary>
    string Direction { get; }
}
