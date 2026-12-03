using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicProducer" />
/// <remarks>
/// Music 1 (2 Dec 2026): the asked length is planned from the model's abilities (<see cref="IMusicLengthPlanner"/>: one piece, or pieces joined
/// by a cross-fade) and made by <see cref="IMusicPieceSet"/>; the estimate adds up the planned pieces' prices. A request without setting
/// values (the video's music step) gets the values saved for its model (<see cref="IMusicModelSettings"/>), so every generator gets them set.
/// Music 5 (3 Dec 2026): the made piece (one, or the joined pieces) is levelled once here (<see cref="IMusicLevel"/>), so the music page and
/// the video get the same level; a levelling failure after a paid piece carries its price (the piece is billed whatever happens next).
/// </remarks>
public sealed class MusicProducer(IMusicGenerators generators, IMusicLengthPlanner planner, IMusicPieceSet pieces, IMusicModelSettings settings,
    IMusicLevel level) : IMusicProducer
{
    /// <inheritdoc />
    public MusicEstimate Estimate(CatalogModel model, double seconds, bool sung)
    {
        ArgumentNullException.ThrowIfNull(model);
        var asked = double.IsFinite(seconds) ? Math.Max(0, (int)Math.Ceiling(seconds)) : 0;
        if (generators.For(model) is not { } generator)
        {
            return new MusicEstimate(asked, 0, false);
        }

        var plan = planner.Plan(generator.Model(model).Abilities, asked, sung);
        var each = plan.Pieces.Select(p => generator.Estimate(model, p)).ToList();
        var usd = each.Sum(e => e.Usd);

        return new MusicEstimate(plan.Seconds, usd, each.All(e => e.Exact)) { Pieces = each.Count };
    }

    /// <inheritdoc />
    public bool Sung(CatalogModel model, bool instrumental, string words)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(words);
        return Model(model)?.Abilities.Sings(instrumental, words) == true;
    }

    /// <inheritdoc />
    public IMusicModel? Model(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return generators.For(model)?.Model(model);
    }

    /// <inheritdoc />
    public async Task<ResolvedModel> ReadyAsync(CatalogModel model, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (generators.For(model) is null || !generators.Ready(model))
        {
            throw new MusicGenerationException("The music model is not installed: " + model.Name) { Code = MusicFailure.Missing };
        }

        try
        {
            return await generators.ResolveAsync(model, cancellationToken).ConfigureAwait(false);
        }
        catch (ModelNotReadyException ex)
        {
            throw new MusicGenerationException(ex.Message, ex) { Code = MusicFailure.Key };
        }
    }

    /// <inheritdoc />
    public async Task<GeneratedMusic> ProduceAsync(MusicGenerationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var generator = generators.For(request.Model.Model)
            ?? throw new MusicGenerationException("The music model is not installed: " + request.Model.Model.Name) { Code = MusicFailure.Missing };
        var music = generator.Model(request.Model.Model);
        var values = request.Settings ?? await settings.LoadAsync(music, cancellationToken).ConfigureAwait(false);
        // Sung: the user's words, or (music 2, K11) words an online model writes itself; sung once, so one piece. The model's one rule, the
        // same the estimate and the prompt use (review of music 2).
        var sung = music.Abilities.Sings(request.Instrumental, request.Lyrics);
        var plan = planner.Plan(music.Abilities, request.Seconds, sung);
        var made = await pieces.MakeAsync(generator, request with { Settings = values }, plan, cancellationToken).ConfigureAwait(false);
        try
        {
            return await level.LevelAsync(made, request.OutputFolder, cancellationToken).ConfigureAwait(false);
        }
        catch (MusicGenerationException ex) when (made.Usd > 0)
        {
            // The made piece is billed: the failure carries its price, so the music page's run and the video's cost line count it.
            throw new MusicGenerationException(ex.Message, ex) { Code = ex.Code, ChargedUsd = made.Usd, ChargedExact = made.Exact };
        }
    }
}
