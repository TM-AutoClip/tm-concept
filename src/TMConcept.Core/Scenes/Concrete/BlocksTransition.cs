namespace TMConcept.Core.Scenes;

/// <summary>Pixel art (F13, style only): the new scene comes in as stair-stepped rows of square blocks (directional).</summary>
public sealed class BlocksTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.Blocks;

    /// <inheritdoc />
    public override int Order => 100;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Medium, TransitionEnergy.High];

    /// <inheritdoc />
    public override bool Directional => true;

    /// <inheritdoc />
    public override bool StyleOnly => true;
}
