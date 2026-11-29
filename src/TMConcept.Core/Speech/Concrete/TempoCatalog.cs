namespace TMConcept.Core.Speech;

/// <summary>
/// The narration tempos from DI (S6 of the code layout report, B16). A reference video sets the tempo nearest to its cuts (S1, 0.1.52; on a
/// log scale of the targets' changes every 10 seconds: 4 / 3 / 1.5), as measuring it in the template did before 0.1.54.
/// </summary>
public sealed class TempoCatalog : ITempoCatalog
{
    private readonly ITempoProfile _default;

    /// <summary>Takes every tempo; one of them must be <see cref="ITempoCatalog.DefaultTempo"/>.</summary>
    public TempoCatalog(IEnumerable<ITempoProfile> tempos)
    {
        ArgumentNullException.ThrowIfNull(tempos);
        All = tempos.OrderBy(t => t.Kind).ToList();
        _default = All.FirstOrDefault(t => t.Kind == ITempoCatalog.DefaultTempo)
            ?? throw new ArgumentException("The default tempo is missing.", nameof(tempos));
    }

    /// <inheritdoc />
    public IReadOnlyList<ITempoProfile> All { get; }

    /// <inheritdoc />
    public ITempoProfile Of(NarrationTempo tempo) => All.FirstOrDefault(t => t.Kind == tempo) ?? _default;

    /// <inheritdoc />
    public ITempoProfile Of(Styles.ITempoSettings? settings)
    {
        if (settings is null)
        {
            return _default;
        }

        return settings.Reference is { } reference ? Nearest(reference.CutsPer10Seconds) : Of(settings.TemplateTempo);
    }

    /// <inheritdoc />
    public ITempoProfile Nearest(double cutsPer10Seconds)
    {
        var value = Math.Max(0.1, cutsPer10Seconds);
        return All.OrderBy(t => Math.Abs(Math.Log(value / t.Target.BeatsPer10Seconds))).First();
    }
}
