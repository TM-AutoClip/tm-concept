namespace TMConcept.Core.Speech;

/// <summary>
/// The common part of the narration tempos (S6, B16): the added silences are the heard ones less the margins every trimmed clip keeps
/// (<see cref="NarrationGaps.LeadKeepMs"/> + <see cref="NarrationGaps.TailKeepMs"/>), so each tempo states only what a listener hears.
/// Until 0.1.61 the added silence alone was 300 / 650 ms (natural), heard as about 0.56 s and 0.91 s; the developer: "1-second breaths are
/// not needed ... 0.25 s is enough". A scene change also has its picture transition on top; it is not waited for.
/// </summary>
public abstract class TempoProfileBase : ITempoProfile
{
    /// <inheritdoc />
    public abstract NarrationTempo Kind { get; }

    /// <inheritdoc />
    public abstract NarrationPacing Heard { get; }

    /// <inheritdoc />
    public NarrationPacing Pacing
    {
        get
        {
            const int margins = NarrationGaps.LeadKeepMs + NarrationGaps.TailKeepMs;
            return new NarrationPacing(Math.Max(0, Heard.SentenceGapMs - margins), Math.Max(0, Heard.SceneGapMs - margins));
        }
    }

    /// <inheritdoc />
    public abstract TempoTarget Target { get; }

    /// <inheritdoc />
    public abstract string MusicTag { get; }

    /// <inheritdoc />
    public virtual string DefaultMood => "uplifting";

    /// <inheritdoc />
    public abstract Scenes.TransitionEnergy Energy { get; }

    /// <inheritdoc />
    public abstract string EaseFamily { get; }

    /// <inheritdoc />
    public virtual string InEaseFamily => EaseFamily;

    /// <inheritdoc />
    public abstract double BeatTolerance { get; }

    /// <inheritdoc />
    public abstract string PromptWord { get; }

    /// <inheritdoc />
    public string RuleName => "the " + PromptWord + " tempo";

    /// <inheritdoc />
    public virtual bool ChecksTooFew => false;

    /// <inheritdoc />
    public virtual bool ChecksTooMany => false;

    /// <inheritdoc />
    public virtual bool DriftsAlong => false;
}
