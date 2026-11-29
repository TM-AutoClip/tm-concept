namespace TMConcept.Core.Speech;

/// <summary>
/// The narration tempos (S6 of the code layout report, B16): every <see cref="ITempoProfile"/> from DI, the one of a value and the one in
/// effect for a video's settings (a reference video sets the tempo nearest to its cuts, else the template's).
/// </summary>
public interface ITempoCatalog
{
    /// <summary>The tempo of a template that has none (and of a video made without a template).</summary>
    const NarrationTempo DefaultTempo = NarrationTempo.Natural;

    /// <summary>Every tempo, in the order of <see cref="NarrationTempo"/>.</summary>
    IReadOnlyList<ITempoProfile> All { get; }

    /// <summary>The profile of <paramref name="tempo"/>; an unknown value reads as <see cref="DefaultTempo"/>.</summary>
    ITempoProfile Of(NarrationTempo tempo);

    /// <summary>
    /// The tempo in effect for <paramref name="settings"/>: with a reference video the one nearest to its cuts (<see cref="Nearest"/>), else the
    /// template's; <see cref="DefaultTempo"/> without settings.
    /// </summary>
    ITempoProfile Of(Styles.ITempoSettings? settings);

    /// <summary>The tempo whose changes every 10 seconds are nearest to <paramref name="cutsPer10Seconds"/> (log scale; a tie takes the first).</summary>
    ITempoProfile Nearest(double cutsPer10Seconds);
}
