namespace TMConcept.Core.Scenes;

/// <summary>
/// The drawer's transition catalog (F1, 0.1.42; a DI service over every <see cref="ITransition"/> since S7 of the code layout report, B17:
/// a transition's length and the default of an energy are the transition's own, so nothing here branches on a name).
/// </summary>
public sealed class TransitionCatalog : ITransitionCatalog
{
    /// <summary>Takes every transition; each energy must have a default (<see cref="ITransition.DefaultAt"/>).</summary>
    public TransitionCatalog(IEnumerable<ITransition> transitions)
    {
        ArgumentNullException.ThrowIfNull(transitions);
        All = transitions.OrderBy(t => t.Order).ToList();
        foreach (var energy in Enum.GetValues<TransitionEnergy>())
        {
            if (!All.Any(t => t.DefaultAt.Contains(energy)))
            {
                throw new ArgumentException($"No transition is the default at {energy}.", nameof(transitions));
            }
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ITransition> All { get; }

    /// <inheritdoc />
    public IReadOnlyList<string> Names(TransitionEnergy energy) =>
        All.Where(t => !t.StyleOnly && t.Energies.Contains(energy)).SelectMany(Names).ToList();

    /// <inheritdoc />
    public IEnumerable<string> Names(ITransition transition)
    {
        ArgumentNullException.ThrowIfNull(transition);
        return transition.Directional ? SceneTransitions.Directions.Select(d => transition.Family + "-" + d) : [transition.Family];
    }

    /// <inheritdoc />
    public IReadOnlyList<ITransition> StyleFamilies(IReadOnlyList<string> families, TransitionEnergy energy)
    {
        ArgumentNullException.ThrowIfNull(families);
        return families.Select(Family).OfType<ITransition>().Where(t => t.Energies.Contains(energy)).Distinct().ToList();
    }

    /// <inheritdoc />
    public ITransition? Family(string? family) => All.FirstOrDefault(t => string.Equals(t.Family, family, StringComparison.Ordinal));

    /// <inheritdoc />
    public string Name(string family, string direction) => Family(family) is { Directional: true } ? family + "-" + direction : family;

    /// <inheritdoc />
    public TransitionMatch? Find(string? name)
    {
        var text = (name ?? string.Empty).Trim().ToLowerInvariant();
        if (Family(text) is { Directional: false } plain)
        {
            return new TransitionMatch(plain, string.Empty);
        }

        var dash = text.LastIndexOf('-');
        if (dash <= 0 || Family(text[..dash]) is not { Directional: true } directional || !SceneTransitions.Directions.Contains(text[(dash + 1)..]))
        {
            return null;
        }

        return new TransitionMatch(directional, text[(dash + 1)..]);
    }

    /// <inheritdoc />
    public bool Allowed(string? name, TransitionEnergy energy) => Find(name) is { } found && found.Transition.Energies.Contains(energy);

    /// <inheritdoc />
    public double Seconds(string family, TransitionEnergy energy) =>
        (Family(family) ?? All.First(t => t.DefaultAt.Contains(energy))).Seconds(energy);

    /// <inheritdoc />
    public string DefaultFamily(TransitionEnergy energy, IReadOnlyList<string> styleFamilies) =>
        StyleFamilies(styleFamilies, energy) is [var style, ..] ? style.Family : All.First(t => t.DefaultAt.Contains(energy)).Family;
}
