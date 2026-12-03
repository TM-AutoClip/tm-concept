using TMConcept.Core.Models;
using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>
/// What every music source shares (S2, 28 Nov 2026): its label key from its name, "plays" and "the user's file" from its inputs, no problem,
/// no model and no price unless it says otherwise, and the form's common parts (file, attribution, levels; music 3: the prompt form and its
/// tag names, kept like the file so switching sources back finds them) in its choice.
/// </summary>
public abstract class MusicSourceHandlerBase : IMusicSourceHandler
{
    /// <inheritdoc />
    public abstract MusicSource Source { get; }

    /// <inheritdoc />
    public abstract int Order { get; }

    /// <inheritdoc />
    public string LabelKey => "style.music." + Source.ToString().ToLowerInvariant();

    /// <inheritdoc />
    public abstract MusicInputs Inputs { get; }

    /// <inheritdoc />
    public bool Plays => Inputs != MusicInputs.None;

    /// <inheritdoc />
    public bool UserFile => Inputs.HasFlag(MusicInputs.File);

    /// <inheritdoc />
    public virtual IEnumerable<VideoStyleProblem> Check(VideoMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        return [];
    }

    /// <inheritdoc />
    public virtual CatalogModel? Model(VideoMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        return null;
    }

    /// <inheritdoc />
    public virtual decimal EstimateUsd(VideoMusic music, double videoSeconds)
    {
        ArgumentNullException.ThrowIfNull(music);
        return 0;
    }

    /// <inheritdoc />
    public abstract Task<PreparedMusic?> PrepareAsync(VideoMusic music, string work, CancellationToken cancellationToken);

    /// <inheritdoc />
    public VideoMusic Compose(MusicFormValues values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new VideoMusic
        {
            Source = Source,
            File = values.File,
            Track = TrackOf(values),
            Generator = GeneratorOf(values),
            Form = values.Form,
            TagNames = values.TagNames.ToDictionary(n => n.Key, n => n.Value.ToList(), StringComparer.Ordinal),
            Attribution = values.Attribution,
            LevelDb = values.LevelDb,
            DuckPercent = values.DuckPercent,
            FadeOutSeconds = values.FadeOutSeconds,
        };
    }

    /// <summary>The track the choice keeps (none unless the source picks one).</summary>
    protected virtual MusicTrack? TrackOf(MusicFormValues values) => null;

    /// <summary>The music model's key the choice keeps (empty unless the source makes music).</summary>
    protected virtual string GeneratorOf(MusicFormValues values) => string.Empty;
}
