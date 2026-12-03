using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Media;
using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicPieceSet" />
/// <remarks>
/// Each piece gets its own folder (the first the request's folder, the next ones <c>piece-2</c>, <c>piece-3</c>… inside it, made before the
/// run) and seed (the request's seed plus its index, so the
/// same request makes the same pieces again). A piece is measured with ffprobe; one that cannot be measured counts as long as it was asked.
/// The joined file is <see cref="JoinedName"/> in the request's folder, exactly the planned length (or what was made, when a paid model made
/// less: no request beyond the shown price). Its price is the sum of the pieces', exact only when every piece's is. A failure after a piece
/// was made (a later piece, a piece too short to join, the join) carries what the made pieces cost (<see cref="MusicGenerationException.ChargedUsd"/>):
/// they are billed whatever happens next.
/// </remarks>
public sealed class MusicPieceSet(IMusicPieceRunner runner, IMusicJoiner joiner, IMediaTools media, ILogger<MusicPieceSet> logger) : IMusicPieceSet
{
    /// <summary>
    /// The joined piece's file name in the request's folder: a 32-bit float WAV (review of music 5), so samples over full scale are kept until
    /// the level step turns the piece down and writes the 24-bit FLAC (an integer file here clipped them first).
    /// </summary>
    public const string JoinedName = "joined.wav";

    /// <inheritdoc />
    public async Task<GeneratedMusic> MakeAsync(IAudioGenerator generator, MusicGenerationRequest request, IMusicLengthPlan plan, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(generator);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(plan);
        var model = request.Model.Model;
        if (!plan.Joins)
        {
            return await runner.RunAsync(generator, request with { Seconds = plan.Pieces[0] }, cancellationToken).ConfigureAwait(false);
        }

        var made = new List<(GeneratedMusic Piece, double Seconds)>();
        try
        {
            return await JoinAsync(generator, request, plan, made, cancellationToken).ConfigureAwait(false);
        }
        catch (MusicGenerationException ex) when (made.Count > 0)
        {
            // The made pieces are billed: the failure carries their price, so the music page's run and the video's cost line count them.
            var charged = made.Sum(m => m.Piece.Usd);
            logger.LogWarning("{Model}: {Pieces} pieces were made ({Usd} USD) before the failure: {Error}", ModelBase.KeyOf(model), made.Count, charged, ex.Message);
            throw new MusicGenerationException(ex.Message, ex) { Code = ex.Code, ChargedUsd = charged, ChargedExact = made.All(m => m.Piece.Exact) };
        }
    }

    /// <summary>Makes the plan's pieces (and more of a free model that made less) into <paramref name="made"/>, then joins them.</summary>
    private async Task<GeneratedMusic> JoinAsync(IAudioGenerator generator, MusicGenerationRequest request, IMusicLengthPlan plan,
        List<(GeneratedMusic Piece, double Seconds)> made, CancellationToken cancellationToken)
    {
        var model = request.Model.Model;

        // A free model may make more pieces when it made less than asked (a song model chooses its own length); a paid one never does.
        var free = generator.Estimate(model, plan.Seconds).Usd == 0;
        var total = 0.0;
        for (var index = 0; index < MusicGenerationRules.MaxPieces; index++)
        {
            var planned = index < plan.Pieces.Count;
            var missing = plan.Seconds - total;
            if (!planned && (missing <= MusicGenerationRules.ShortSeconds || !free))
            {
                break;
            }

            var asked = planned ? plan.Pieces[index] : (int)Math.Ceiling(missing + plan.CrossfadeSeconds);
            var pieces = Math.Max(plan.Pieces.Count, index + 1);
            var piece = request with
            {
                Seconds = Math.Max(asked, MusicGenerationRules.MinSeconds),
                Seed = (int)((request.Seed + (long)index) % int.MaxValue),
                OutputFolder = Folder(request.OutputFolder, index),
                Progress = request.Progress is { } target ? new MusicPieceProgress(target, index + 1, pieces) : null,
            };
            logger.LogInformation("Music length {Seconds} s: piece {Piece}/{Pieces} of {Asked} s{Extra}", plan.Seconds, index + 1, pieces, piece.Seconds,
                planned ? string.Empty : " (the model made less than asked)");
            Directory.CreateDirectory(piece.OutputFolder);
            var result = await runner.RunAsync(generator, piece, cancellationToken).ConfigureAwait(false);
            var seconds = await SecondsAsync(result.File, cancellationToken).ConfigureAwait(false) ?? piece.Seconds;

            // Kept before the check below: a piece too short to join is billed all the same.
            made.Add((result, seconds));
            if (made.Count > 1 && seconds <= plan.CrossfadeSeconds)
            {
                throw new MusicGenerationException($"{model.Name} made a piece of {seconds:0.0} s, too short to join.") { Code = MusicFailure.Empty };
            }

            total = made.Sum(m => m.Seconds) - ((made.Count - 1) * plan.CrossfadeSeconds);
            if (index + 1 >= plan.Pieces.Count && total >= plan.Seconds - MusicGenerationRules.ShortSeconds)
            {
                break;
            }
        }

        if (total < plan.Seconds - MusicGenerationRules.ShortSeconds)
        {
            logger.LogWarning("{Model} made {Made:0.0} s of the {Seconds} s asked ({Pieces} pieces{Paid}); the video loops what was made", ModelBase.KeyOf(model),
                total, plan.Seconds, made.Count, free ? string.Empty : "; a paid model gets no request beyond its shown price");
        }

        if (made.Count == 1)
        {
            // One piece that is long enough (or all a paid model makes) is kept as the model made it.
            return made[0].Piece;
        }

        var output = Path.Combine(request.OutputFolder, JoinedName);
        var length = (int)Math.Min(plan.Seconds, Math.Floor(total));
        await joiner.JoinAsync([.. made.Select(m => m.Piece.File)], plan.CrossfadeSeconds, length, output, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Music length: {Pieces} pieces joined into {Seconds} s with {Fade:0.0} s cross-fades", made.Count, length, plan.CrossfadeSeconds);
        return new GeneratedMusic(output, made.Sum(m => m.Piece.Usd), made.All(m => m.Piece.Exact));
    }

    /// <summary>The folder of the piece at <paramref name="index"/>: the first in the request's own folder, the next ones each in a folder of its own inside.</summary>
    private static string Folder(string folder, int index) =>
        index == 0 ? folder : Path.Combine(folder, "piece-" + (index + 1).ToString(CultureInfo.InvariantCulture));

    /// <summary>The piece's length; null when it cannot be read now (ffmpeg not installed yet: the piece counts as long as it was asked).</summary>
    private async Task<double?> SecondsAsync(string file, CancellationToken cancellationToken)
    {
        try
        {
            return await media.AudioDurationAsync(file, cancellationToken).ConfigureAwait(false) is { } ms ? ms / 1000.0 : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            logger.LogInformation("Music length: a piece's length could not be read now ({Error}); it counts as asked", ex.Message);
            return null;
        }
    }
}
