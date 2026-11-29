namespace TMConcept.Core.Scenes;

/// <summary>
/// The common part of the transitions (S7, B17): no direction, offered to every video, the default of no energy, and as long as the energy's
/// usual length (calm <see cref="SceneTransitions.CalmSeconds"/>, medium <see cref="SceneTransitions.MediumSeconds"/>, high
/// <see cref="SceneTransitions.HighSeconds"/>).
/// </summary>
public abstract class TransitionBase : ITransition
{
    /// <summary>The usual seconds at each energy: a table, not a switch (a new energy is a new row; an unknown one reads as medium).</summary>
    private static readonly IReadOnlyDictionary<TransitionEnergy, double> EnergySeconds = new Dictionary<TransitionEnergy, double>
    {
        [TransitionEnergy.Calm] = SceneTransitions.CalmSeconds,
        [TransitionEnergy.Medium] = SceneTransitions.MediumSeconds,
        [TransitionEnergy.High] = SceneTransitions.HighSeconds,
    };

    /// <inheritdoc />
    public abstract string Family { get; }

    /// <inheritdoc />
    public virtual bool Directional => false;

    /// <inheritdoc />
    public abstract IReadOnlyList<TransitionEnergy> Energies { get; }

    /// <inheritdoc />
    public virtual bool StyleOnly => false;

    /// <inheritdoc />
    public virtual IReadOnlyList<TransitionEnergy> DefaultAt { get; } = [];

    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public virtual double Seconds(TransitionEnergy energy) =>
        EnergySeconds.TryGetValue(energy, out var seconds) ? seconds : SceneTransitions.MediumSeconds;
}
