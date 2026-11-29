namespace TMConcept.Core.Scenes;

/// <summary>The camera flies through (high energy only); always the same length, both halves together.</summary>
public sealed class ZoomThroughTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.ZoomThrough;

    /// <inheritdoc />
    public override int Order => 70;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.High];

    /// <inheritdoc />
    public override double Seconds(TransitionEnergy energy) => SceneTransitions.ZoomThroughSeconds;
}
