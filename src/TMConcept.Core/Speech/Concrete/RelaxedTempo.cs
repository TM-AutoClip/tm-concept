namespace TMConcept.Core.Speech;

/// <summary>
/// Relaxed: long pauses (0.4 s between sentences, 0.5 s between scenes), about 1.5 changes in 10 s with a camera move on 2 beats in 10
/// (sine.inOut), slow and calm music, calm transitions, a wide beat tolerance (0.35 s); the plan rule finds too many changes.
/// </summary>
public sealed class RelaxedTempo : TempoProfileBase
{
    /// <inheritdoc />
    public override NarrationTempo Kind => NarrationTempo.Relaxed;

    /// <inheritdoc />
    public override NarrationPacing Heard { get; } = new(400, 500);

    /// <inheritdoc />
    public override TempoTarget Target { get; } = new(1.5, 0.2, ["sine.inOut"], Checked: true);

    /// <inheritdoc />
    public override string MusicTag => Music.MusicTags.Slow;

    /// <inheritdoc />
    public override string DefaultMood => "calm";

    /// <inheritdoc />
    public override Scenes.TransitionEnergy Energy => Scenes.TransitionEnergy.Calm;

    /// <inheritdoc />
    public override string EaseFamily => "sine";

    /// <inheritdoc />
    public override double BeatTolerance => 0.35;

    /// <inheritdoc />
    public override string PromptWord => "relaxed";

    /// <inheritdoc />
    public override bool ChecksTooMany => true;
}
