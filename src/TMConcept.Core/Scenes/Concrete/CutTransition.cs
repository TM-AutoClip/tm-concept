namespace TMConcept.Core.Scenes;

/// <summary>A hard cut (any energy); it takes no time.</summary>
public sealed class CutTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.Cut;

    /// <inheritdoc />
    public override int Order => 10;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Calm, TransitionEnergy.Medium, TransitionEnergy.High];

    /// <inheritdoc />
    public override double Seconds(TransitionEnergy energy) => 0;
}
