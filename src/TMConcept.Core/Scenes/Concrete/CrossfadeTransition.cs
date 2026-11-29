namespace TMConcept.Core.Scenes;

/// <summary>The new scene fades in over the old one (no direction); the calm default.</summary>
public sealed class CrossfadeTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.Crossfade;

    /// <inheritdoc />
    public override int Order => 20;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Calm, TransitionEnergy.Medium];

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> DefaultAt { get; } = [TransitionEnergy.Calm];
}
