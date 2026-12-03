namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicLengthPlanner" />
/// <remarks>
/// The asked length is kept within <see cref="MusicGenerationRules.MinSeconds"/>–<see cref="MusicGenerationRules.MaxSeconds"/>. With <c>n</c>
/// pieces of <c>L</c> seconds and a cross-fade of <c>c</c>, the joined length is <c>n·L − (n−1)·c</c>: the fewest pieces of at most the model's
/// longest that reach the asked length, all of the same length (the last one cut). Measured on 2 Dec 2026's table: AudioLDM 2 Large (20 s)
/// makes 60 s as 4 × 17 s, MusicGen (30 s) as 3 × 22 s, Lyria 3 Clip (always 30 s) as 3 clips. At most <see cref="MusicGenerationRules.MaxPieces"/>
/// pieces: a model with very short pieces (MAGNeT 10 s) stops there and a longer video loops the result.
/// </remarks>
public sealed class MusicLengthPlanner : IMusicLengthPlanner
{
    /// <inheritdoc />
    public MusicLengthPlan Plan(IMusicAbilities abilities, int seconds, bool sung)
    {
        ArgumentNullException.ThrowIfNull(abilities);
        var asked = Math.Clamp(seconds, MusicGenerationRules.MinSeconds, MusicGenerationRules.MaxSeconds);
        var longest = Math.Max(1, abilities.MaxSeconds);

        // A short piece of a model whose longest is short gets a shorter cross-fade (a quarter of the piece at most).
        var fade = Math.Min(MusicGenerationRules.CrossfadeSeconds, longest / 4.0);
        // One piece is at least the model's shortest: a fixed-length model is asked its own length (it makes that whatever is asked).
        var one = Math.Max(Math.Min(asked, longest), Math.Min(abilities.ShortestSeconds, longest));
        if (sung || !abilities.JoinsPieces)
        {
            // Words are never sung twice, and a whole paid song is not joined to another: one piece, a longer video loops it.
            return new MusicLengthPlan(one, [one], fade, Joins: false);
        }

        if (asked <= longest)
        {
            return new MusicLengthPlan(one, [one], fade, Joins: true);
        }

        var count = Math.Min((int)Math.Ceiling((asked - fade) / (longest - fade)), MusicGenerationRules.MaxPieces);
        var each = Math.Min(longest, (int)Math.Ceiling((asked + ((count - 1) * fade)) / count));
        var reached = (int)Math.Floor((count * each) - ((count - 1) * fade));
        return new MusicLengthPlan(Math.Min(asked, reached), [.. Enumerable.Repeat(each, count)], fade, Joins: true);
    }
}
