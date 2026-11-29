namespace TMConcept.Core.Speech;

/// <summary>
/// Tight: short breaths (0.15 s between sentences, 0.2 s between scenes), about 4 changes in 10 s with a camera move on 6 beats in 10
/// (expo.out / back.out), fast music, high-energy transitions, a narrow beat tolerance (0.12 s); the plan rule finds too few changes.
/// </summary>
public sealed class TightTempo : TempoProfileBase
{
    /// <inheritdoc />
    public override NarrationTempo Kind => NarrationTempo.Tight;

    /// <inheritdoc />
    public override NarrationPacing Heard { get; } = new(150, 200);

    /// <inheritdoc />
    public override TempoTarget Target { get; } = new(4, 0.6, ["expo.out", "back.out"], Checked: true);

    /// <inheritdoc />
    public override string MusicTag => Music.MusicTags.Fast;

    /// <inheritdoc />
    public override Scenes.TransitionEnergy Energy => Scenes.TransitionEnergy.High;

    /// <inheritdoc />
    public override string EaseFamily => "expo";

    /// <inheritdoc />
    public override string InEaseFamily => "power3";

    /// <inheritdoc />
    public override double BeatTolerance => 0.12;

    /// <inheritdoc />
    public override string PromptWord => "tight";

    /// <inheritdoc />
    public override bool ChecksTooFew => true;

    /// <inheritdoc />
    public override bool DriftsAlong => true;
}
