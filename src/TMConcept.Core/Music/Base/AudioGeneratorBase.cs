using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// The length and price every music generator shares (0.1.46, C5; one base since S2 of 28 Nov 2026, the static <c>MusicPricing</c> before):
/// prices come from the catalog, updated by <c>pricing/prices.json</c>. The length of ONE piece comes from the model's abilities only (review
/// of music 1: until then from the catalog's <c>musicSeconds</c> and per-piece price, a second source of the same facts): the asked length
/// between the model's shortest (a fixed-length model's own length: Lyria 3 Clip makes 30 s, $0.04) and its longest
/// (<see cref="IMusicAbilities.MaxSeconds"/> of its <see cref="Model"/>; ElevenLabs Music: $0.15 a minute, up to 600 s); a model billed per
/// song costs its song's price whatever the length (Lyria 3.5: $0.08). A longer length is made in pieces (<see cref="IMusicLengthPlanner"/>)
/// and the producer adds their prices. A local model costs nothing. S8 (29 Nov 2026): the base of music and sound effect generators alike (<see cref="IAudioGenerator"/>);
/// a generator names what it makes (<see cref="Kinds"/>) and which models (<see cref="Makes"/>), the base answers <see cref="Handles"/> from both;
/// music 1: it gives each of its models' music model (<see cref="Describe"/>).
/// </summary>
public abstract class AudioGeneratorBase : IAudioGenerator
{
    /// <inheritdoc />
    public abstract AudioKind Kinds { get; }

    /// <inheritdoc />
    public bool Handles(CatalogModel model, AudioKind kind)
    {
        ArgumentNullException.ThrowIfNull(model);
        return kind != AudioKind.None && Kinds.HasFlag(kind) && Makes(model);
    }

    /// <inheritdoc />
    public IMusicModel Model(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Makes(model) ? Describe(model) : throw new ArgumentException(model.Name + " is not one of this generator's models.", nameof(model));
    }

    /// <inheritdoc />
    public abstract bool Ready(CatalogModel model);

    /// <inheritdoc />
    public abstract Task<GeneratedMusic> GenerateAsync(MusicGenerationRequest request, CancellationToken cancellationToken);

    /// <inheritdoc />
    public MusicEstimate Estimate(CatalogModel model, double seconds)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (!Makes(model))
        {
            throw new ArgumentException(model.Name + " is not one of this generator's models.", nameof(model));
        }

        var asked = Seconds(model, seconds);
        return new MusicEstimate(asked, Usd(model, asked), Exact(model));
    }

    /// <summary>Whether <paramref name="model"/> is one of the models it makes sound with (whatever the kind asked).</summary>
    protected abstract bool Makes(CatalogModel model);

    /// <summary>The music model of <paramref name="model"/>, one of its own (its sealed model class over the catalog entry).</summary>
    protected abstract IMusicModel Describe(CatalogModel model);

    /// <summary>The made piece of <paramref name="seconds"/> with its price (what the generator was asked, as it really asked it).</summary>
    protected static GeneratedMusic Made(string file, CatalogModel model, int seconds)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new GeneratedMusic(file, Usd(model, seconds), Exact(model));
    }

    /// <summary>
    /// The seconds of one piece asked of <paramref name="model"/> for <paramref name="videoSeconds"/>: at least its shortest (a fixed-length
    /// model's own length) and <see cref="MusicGenerationRules.MinSeconds"/>, at most its longest.
    /// </summary>
    private int Seconds(CatalogModel model, double videoSeconds)
    {
        var abilities = Describe(model).Abilities;
        var longest = Math.Max(1, abilities.MaxSeconds);
        var shortest = Math.Min(Math.Max(MusicGenerationRules.MinSeconds, abilities.ShortestSeconds), longest);
        var wanted = double.IsFinite(videoSeconds) ? (int)Math.Ceiling(videoSeconds) : MusicGenerationRules.MinSeconds;
        return Math.Clamp(wanted, shortest, longest);
    }

    /// <summary>What <paramref name="seconds"/> of <paramref name="model"/>'s music cost (rounded to a millionth of a dollar).</summary>
    private static decimal Usd(CatalogModel model, int seconds)
    {
        if (model.Origin == ModelOrigin.Local)
        {
            return 0;
        }

        return model.MusicUsdPerPiece > 0
            ? model.MusicUsdPerPiece
            : decimal.Round(model.MusicUsdPerMinute * seconds / 60m, 6, MidpointRounding.AwayFromZero);
    }

    /// <summary>Whether the price is exact (per piece) rather than worked out from the length (per minute; the provider's rounding unknown).</summary>
    private static bool Exact(CatalogModel model) => model.Origin == ModelOrigin.Local || model.MusicUsdPerPiece > 0;
}
