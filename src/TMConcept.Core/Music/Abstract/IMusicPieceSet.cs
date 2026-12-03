namespace TMConcept.Core.Music;

/// <summary>
/// Makes a planned length (music 1): the plan's pieces one after the other through <see cref="IMusicPieceRunner"/> (each with its own seed and
/// folder, under the graphics card's lock for a local model), measures what came back, makes another piece when a free model made less than
/// asked (never a paid one: its price was shown before the start), and joins them (<see cref="IMusicJoiner"/>). A single piece that is long
/// enough is returned as it was made.
/// </summary>
public interface IMusicPieceSet
{
    /// <summary>Makes <paramref name="request"/> with <paramref name="generator"/> after <paramref name="plan"/>.</summary>
    Task<GeneratedMusic> MakeAsync(IAudioGenerator generator, MusicGenerationRequest request, IMusicLengthPlan plan, CancellationToken cancellationToken);
}
