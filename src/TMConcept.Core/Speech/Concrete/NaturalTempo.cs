namespace TMConcept.Core.Speech;

/// <summary>
/// Natural (the default): 0.25 s between sentences, 0.3 s between scenes, about 3 changes in 10 s with a camera move on 4 beats in 10
/// (power2.inOut, the camera before 0.1.42), medium music, medium transitions, a beat tolerance of 0.25 s. Every plan before 0.1.42 was made
/// for it, so its targets are asked for and never checked.
/// </summary>
public sealed class NaturalTempo : TempoProfileBase
{
    /// <inheritdoc />
    public override NarrationTempo Kind => NarrationTempo.Natural;

    /// <inheritdoc />
    public override NarrationPacing Heard { get; } = new(250, 300);

    /// <inheritdoc />
    public override TempoTarget Target { get; } = new(3, 0.4, ["power2.inOut"], Checked: false);

    /// <inheritdoc />
    public override string MusicTag => Music.MusicTags.Medium;

    /// <inheritdoc />
    public override Scenes.TransitionEnergy Energy => Scenes.TransitionEnergy.Medium;

    /// <inheritdoc />
    public override string EaseFamily => "power2";

    /// <inheritdoc />
    public override double BeatTolerance => 0.25;

    /// <inheritdoc />
    public override string PromptWord => "natural";
}
