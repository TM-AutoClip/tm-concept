namespace TMConcept.Core.Scenes;

/// <summary>The new scene slides in over the old one, which stays (directional); the medium default.</summary>
public sealed class SlideTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.Slide;

    /// <inheritdoc />
    public override int Order => 40;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Calm, TransitionEnergy.Medium, TransitionEnergy.High];

    /// <inheritdoc />
    public override bool Directional => true;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> DefaultAt { get; } = [TransitionEnergy.Medium];
}
