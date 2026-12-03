namespace TMConcept.Core.Music;

/// <summary>
/// A genre of the music prompt form (music 2; report <c>concept-sahne-muzik-plani</c> §5, K8: genre + subgenre) with its usual tempo: an
/// empty tempo field asks for this range (and its middle where a model takes one number).
/// </summary>
public interface IMusicGenre : IMusicWord
{
    /// <summary>The slowest usual tempo (beats per minute; 0 for a subgenre without its own range = its genre's).</summary>
    int MinBpm { get; }

    /// <summary>The fastest usual tempo (beats per minute; 0 for a subgenre without its own range = its genre's).</summary>
    int MaxBpm { get; }

    /// <summary>Its subgenres (empty for a subgenre).</summary>
    IReadOnlyList<IMusicGenre> Subgenres { get; }
}
