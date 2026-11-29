namespace TMConcept.Core.Scenes;

/// <summary>The new scene is uncovered by an edge sweeping across, like an eraser on a board (directional).</summary>
public sealed class WipeTransition : TransitionBase
{
    /// <inheritdoc />
    public override string Family => SceneTransitions.Wipe;

    /// <inheritdoc />
    public override int Order => 50;

    /// <inheritdoc />
    public override IReadOnlyList<TransitionEnergy> Energies { get; } = [TransitionEnergy.Medium, TransitionEnergy.High];

    /// <inheritdoc />
    public override bool Directional => true;
}
