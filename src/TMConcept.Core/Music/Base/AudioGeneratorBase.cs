using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// The length and price every music generator shares (0.1.46, C5; one base since S2 of 28 Nov 2026, the static <c>MusicPricing</c> before):
/// prices come from the catalog, updated by <c>pricing/prices.json</c>. A model with a fixed piece length makes that (Lyria 3 Clip: 30 s,
/// $0.04); a model billed per song makes one song (Lyria 3.5: $0.08); a model billed per minute makes the video's length up to
/// <see cref="MusicGenerationRules.MaxSeconds"/> (ElevenLabs Music: $0.15 a minute). A shorter piece is looped (F8); no second piece is ever
/// made. A local model costs nothing. S8 (29 Nov 2026): the base of music and sound effect generators alike (<see cref="IAudioGenerator"/>);
/// a generator names what it makes (<see cref="Kinds"/>) and which models (<see cref="Makes"/>), the base answers <see cref="Handles"/> from both.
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
    public abstract bool Ready(CatalogModel model);

    /// <inheritdoc />
    public abstract Task<GeneratedMusic> GenerateAsync(MusicGenerationRequest request, CancellationToken cancellationToken);

    /// <inheritdoc />
    public MusicEstimate Estimate(CatalogModel model, double seconds)
    {
        ArgumentNullException.ThrowIfNull(model);
        var asked = Seconds(model, seconds);
        return new MusicEstimate(asked, Usd(model, asked), Exact(model));
    }

    /// <summary>Whether <paramref name="model"/> is one of the models it makes sound with (whatever the kind asked).</summary>
    protected abstract bool Makes(CatalogModel model);

    /// <summary>The made piece of <paramref name="seconds"/> with its price (what the generator was asked, as it really asked it).</summary>
    protected static GeneratedMusic Made(string file, CatalogModel model, int seconds)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new GeneratedMusic(file, Usd(model, seconds), Exact(model));
    }

    /// <summary>The seconds asked of <paramref name="model"/> for a video of <paramref name="videoSeconds"/>.</summary>
    private static int Seconds(CatalogModel model, double videoSeconds)
    {
        if (model.MusicSeconds > 0)
        {
            return model.MusicSeconds;
        }

        if (model.MusicUsdPerPiece > 0)
        {
            return MusicGenerationRules.SongSeconds;
        }

        var wanted = double.IsFinite(videoSeconds) ? (int)Math.Ceiling(videoSeconds) : MusicGenerationRules.MinSeconds;
        return Math.Clamp(wanted, MusicGenerationRules.MinSeconds, MusicGenerationRules.MaxSeconds);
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
