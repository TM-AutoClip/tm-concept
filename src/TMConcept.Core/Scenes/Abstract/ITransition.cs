namespace TMConcept.Core.Scenes;

/// <summary>
/// One kind of scene transition of the app's drawer (F1, 0.1.42; one class each since S7 of the code layout report, B17, so a new transition
/// is a new class and a DI registration, never a new branch on its name): its family name (<c>push</c>; kept in the scene's plan, read by
/// <c>plan.js</c>), whether it goes in a direction (then its full name carries the direction, <c>push-left</c>), the energies it may be used
/// at, how long it lasts at each and the energies whose default it is when the plan chose none.
/// </summary>
public interface ITransition
{
    /// <summary>The family name (<see cref="SceneTransitions"/>), as the plan JSON and the drawer spell it.</summary>
    string Family { get; }

    /// <summary>Whether it goes in a direction (its full name then ends with one of <see cref="SceneTransitions.Directions"/>).</summary>
    bool Directional { get; }

    /// <summary>The energies it may be used at.</summary>
    IReadOnlyList<TransitionEnergy> Energies { get; }

    /// <summary>
    /// Offered only to a drawing style that names it in its families (F13, 0.1.51; the pixel art dissolve, iris and blocks), never to a video
    /// without one.
    /// </summary>
    bool StyleOnly { get; }

    /// <summary>The energies at which it is the family of a scene whose plan chose none (and whose style has none that fits).</summary>
    IReadOnlyList<TransitionEnergy> DefaultAt { get; }

    /// <summary>Its place in the catalog (the order the plan prompt lists the names in).</summary>
    int Order { get; }

    /// <summary>Seconds it lasts at <paramref name="energy"/>.</summary>
    double Seconds(TransitionEnergy energy);
}
