namespace TMConcept.Core.Scenes;

/// <summary>Pixel art (F13, style only): the new scene opens in a growing circle from the middle.</summary>
public sealed class IrisTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.Iris;

    /// <inheritdoc />
    public override int Order => 90;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Medium, TransitionEnergy.High];

    /// <inheritdoc />
    public override bool StyleOnly => true;
}
