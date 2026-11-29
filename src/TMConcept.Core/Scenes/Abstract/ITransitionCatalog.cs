namespace TMConcept.Core.Scenes;

/// <summary>
/// The drawer's transition catalog from DI (S7 of the code layout report, B17; every <see cref="ITransition"/>, in their order; the energy
/// of a tempo is the tempo's own, <see cref="Speech.ITempoProfile.Energy"/>): the names allowed at an energy, what a name means, how long it
/// lasts and the default of an energy or a drawing style's families. Names are text only at the plan JSON and the drawer.
/// </summary>
public interface ITransitionCatalog
{
    /// <summary>Every transition, in catalog order.</summary>
    IReadOnlyList<ITransition> All { get; }

    /// <summary>
    /// Every full name allowed at <paramref name="energy"/> for a video without a style family, in catalog order (a directional one once per
    /// direction; the style-only families are left out).
    /// </summary>
    IReadOnlyList<string> Names(TransitionEnergy energy);

    /// <summary>Every full name of <paramref name="transition"/> (one per direction for a directional one).</summary>
    IEnumerable<string> Names(ITransition transition);

    /// <summary>
    /// The transitions of a drawing style's families (<paramref name="families"/>, <see cref="Styles.DrawStyleDefinition.Families"/>) that
    /// are in the catalog and fit <paramref name="energy"/>, in the style's order; empty = the style has none that fits.
    /// </summary>
    IReadOnlyList<ITransition> StyleFamilies(IReadOnlyList<string> families, TransitionEnergy energy);

    /// <summary>The transition of a family name (null when there is none).</summary>
    ITransition? Family(string? family);

    /// <summary>The full name of a family in a direction (<c>push-left</c>); a family without direction keeps its name.</summary>
    string Name(string family, string direction);

    /// <summary>
    /// What a full name means: its transition and its direction (empty for one without direction); null for a name that is not in the
    /// catalog (a directional family without a known direction, or a direction on one that has none). Any letter case.
    /// </summary>
    TransitionMatch? Find(string? name);

    /// <summary>Whether <paramref name="name"/> is in the catalog and may be used at <paramref name="energy"/>.</summary>
    bool Allowed(string? name, TransitionEnergy energy);

    /// <summary>Seconds of a family at an energy (an unknown family lasts as long as the energy's default).</summary>
    double Seconds(string family, TransitionEnergy energy);

    /// <summary>
    /// The family a scene gets when the plan chose none (or one that does not fit): the first of the drawing style's
    /// <paramref name="styleFamilies"/> that fits the energy, otherwise the energy's own (<see cref="ITransition.DefaultAt"/>).
    /// </summary>
    string DefaultFamily(TransitionEnergy energy, IReadOnlyList<string> styleFamilies);
}
