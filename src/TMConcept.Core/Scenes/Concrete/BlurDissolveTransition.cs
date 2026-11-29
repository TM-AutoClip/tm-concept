namespace TMConcept.Core.Scenes;

/// <summary>The new scene fades in out of a blur (at most 10 px) while the old one blurs away.</summary>
public sealed class BlurDissolveTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.BlurDissolve;

    /// <inheritdoc />
    public override int Order => 30;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Calm, TransitionEnergy.Medium];
}
