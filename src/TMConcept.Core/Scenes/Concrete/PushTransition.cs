namespace TMConcept.Core.Scenes;

/// <summary>The new scene pushes the old one out, both moving the same way (directional); the high default.</summary>
public sealed class PushTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.Push;

    /// <inheritdoc />
    public override int Order => 60;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Medium, TransitionEnergy.High];

    /// <inheritdoc />
    public override bool Directional => true;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> DefaultAt { get; } = [TransitionEnergy.High];
}
