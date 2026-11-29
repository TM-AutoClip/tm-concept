namespace TMConcept.Core.Scenes;

/// <summary>Pixel art (F13, style only): the new scene shows through an ordered dither pattern over the old one.</summary>
public sealed class DissolveTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.Dissolve;

    /// <inheritdoc />
    public override int Order => 80;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Calm, TransitionEnergy.Medium, TransitionEnergy.High];

    /// <inheritdoc />
    public override bool StyleOnly => true;
}
