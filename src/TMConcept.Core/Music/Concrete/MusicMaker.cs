using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Extensions.Logging;
using TMConcept.Core.DiskSpace;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicMaker" />
/// <remarks>
/// The piece itself is made by the shared <see cref="IMusicProducer"/> (S2: the model checked, its key resolved, run under the graphics
/// card's lock, every failure as a <see cref="MusicGenerationException"/>), the same as a video's music. A piece of an online model is a run of its own
/// (<see cref="RunKind.Music"/>), so the month's spending counts it with its exact or estimated price. The piece's work folder is removed when
/// it ends however it ends (<see cref="IWorkFolderRemover"/>: a stopped script's process has exited by then, the remover still tries a few
/// times); a folder a closed app left is removed by the start-up sweep (<see cref="ActiveFolders"/> are never swept).
/// </remarks>
public sealed class MusicMaker(IMusicProducer producer, IMusicAudio audio, IMyMusic collection, IRunStore runs, IAppPaths paths,
    IWorkFolderRemover remover, TimeProvider clock, ILogger<MusicMaker> logger) : IMusicMaker
{
    private readonly ConcurrentDictionary<string, byte> _active = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public IReadOnlyCollection<string> ActiveFolders => [.. _active.Keys];

    /// <inheritdoc />
    public MusicEstimate Estimate(CatalogModel model, int seconds, bool sung)
    {
        ArgumentNullException.ThrowIfNull(model);
        return producer.Estimate(model, seconds, sung);
    }

    /// <summary>The prompt sent to the model: the user's words, the measured tempo and, without words, the instrumental note.</summary>
    public static string Prompt(string prompt, int? bpm, bool instrumental)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        var text = prompt.Trim()
            + (bpm is { } b ? string.Create(CultureInfo.InvariantCulture, $", about {b} BPM") : string.Empty)
            + (instrumental ? ", instrumental only, no vocals, no singing" : string.Empty);
        return text.Length > MusicGenerationRules.MaxPromptCharacters ? text[..MusicGenerationRules.MaxPromptCharacters] : text;
    }

    /// <summary>
    /// The words a piece sings (28 Nov 2026): the request's own, trimmed and cut to <see cref="MusicGenerationRules.MaxLyricsCharacters"/>, only
    /// for a model that sings them (its <paramref name="abilities"/>, review of music 1: never the catalog's flag) with "Instrumental" off; empty
    /// otherwise (an instrumental piece).
    /// </summary>
    public static string Lyrics(MusicMakeRequest request, IMusicAbilities abilities)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(abilities);
        if (request.Instrumental || !abilities.Lyrics)
        {
            return string.Empty;
        }

        var text = request.Lyrics.Trim();
        return text.Length > MusicGenerationRules.MaxLyricsCharacters ? text[..MusicGenerationRules.MaxLyricsCharacters] : text;
    }

    /// <summary>The name of a piece without one: the prompt's first words.</summary>
    public static string TitleOf(string prompt)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        var words = prompt.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(MusicGenerationRules.TitleWords);
        var title = string.Join(' ', words);
        return title.Length > MusicGenerationRules.TitleCharacters ? title[..MusicGenerationRules.TitleCharacters] : title;
    }

    /// <inheritdoc />
    public async Task<MyMusicEntry> MakeAsync(MusicMakeRequest request, IProgress<string>? progress, IProgress<MusicProgress>? piece,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Prompt))
        {
            throw new MusicGenerationException("Write what the music should be like.") { Code = MusicFailure.Prompt };
        }

        var resolved = await producer.ReadyAsync(request.Model, cancellationToken).ConfigureAwait(false);
        var folder = Path.Combine(paths.WorkDirectory, MusicGenerationRules.MakeWorkFolder, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        _active[folder] = 0;
        try
        {
            int? bpm = null;
            var referenceName = string.Empty;
            if (request.ReferenceFile is { Length: > 0 } reference)
            {
                progress?.Report("reference");
                referenceName = Path.GetFileName(reference);
                bpm = await TempoAsync(reference, folder, cancellationToken).ConfigureAwait(false);
            }

            // The words decide the plan as they decide the piece: sung once, one piece.
            var music = producer.Model(request.Model)
                ?? throw new MusicGenerationException("The music model is not installed: " + request.Model.Name) { Code = MusicFailure.Missing };
            var lyrics = Lyrics(request, music.Abilities);
            var estimate = Estimate(request.Model, request.Seconds, sung: lyrics.Length > 0);
            var (usd, seconds) = (estimate.Usd, estimate.Seconds);
            var prompt = Prompt(request.Prompt, bpm, request.Instrumental);
            var output = Path.Combine(folder, "out");

            // A new seed for every press: "Üret" again with the same words makes another piece (the seed is in the log to make it again).
            var seed = Random.Shared.Next(1, int.MaxValue);
            logger.LogInformation("Music page: {Model}, {Seconds} s, {Bpm} bpm, {Words}, seed {Seed}", ModelBase.KeyOf(request.Model), seconds,
                bpm?.ToString(CultureInfo.InvariantCulture) ?? "-", request.Instrumental ? "instrumental" : "with words", seed);
            progress?.Report("generate");
            var asked = new MusicGenerationRequest(resolved, prompt, seconds, bpm, request.Instrumental, output, seed, lyrics)
            {
                Progress = piece,
                Settings = request.Settings,
            };
            var made = await GenerateAsync(asked, request.Prompt.Trim(), usd, cancellationToken).ConfigureAwait(false);
            progress?.Report("save");
            var title = request.Title.Trim().Length > 0 ? request.Title.Trim() : TitleOf(request.Prompt);
            return await collection.AddGeneratedAsync(new GeneratedPiece(made.File, title, ModelBase.KeyOf(request.Model), request.Prompt.Trim(), referenceName,
                made.Usd, bpm ?? 0), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // After a cancel too: the token is already canceled, the pauses between tries must not end with it.
            await remover.RemoveAsync(folder, CancellationToken.None).ConfigureAwait(false);
            _active.TryRemove(folder, out _);
        }
    }

    /// <summary>Makes the piece; an online model's piece is kept as a run (succeeded with its price, failed, or canceled with its estimate).</summary>
    private async Task<GeneratedMusic> GenerateAsync(MusicGenerationRequest piece, string prompt, decimal estimate, CancellationToken cancellationToken)
    {
        var model = piece.Model.Model;
        if (model.Origin == ModelOrigin.Local)
        {
            return await producer.ProduceAsync(piece, cancellationToken).ConfigureAwait(false);
        }

        var run = new Run
        {
            Kind = RunKind.Music,
            Provider = model.Provider,
            Model = model.Id,
            KeyLabel = piece.Model.Key.Label,
            Requested = 1,
            ExtraPrompt = prompt,
            EstimateMinUsd = estimate,
            EstimateMaxUsd = estimate,
            StartedAtUtc = clock.GetUtcNow(),
        };
        await runs.AddAsync(run, CancellationToken.None).ConfigureAwait(false);
        try
        {
            var made = await producer.ProduceAsync(piece, cancellationToken).ConfigureAwait(false);
            run.Accepted = 1;
            run.ActualUsd = made.Usd;
            run.CostExact = made.Exact;
            run.Status = RunStatus.Succeeded;
            return made;
        }
        catch (OperationCanceledException)
        {
            // The request may already be billed: counted as the estimate, so the month's spending does not miss it.
            run.ActualUsd = estimate;
            run.CostExact = false;
            run.Status = RunStatus.Canceled;
            run.Error = "canceled";
            throw;
        }
        catch (MusicGenerationException ex)
        {
            // Review of music 1: the pieces made before a later piece or the join failed are billed; the month's spending counts them.
            run.ActualUsd = ex.ChargedUsd;
            run.CostExact = ex.ChargedExact;
            run.Status = RunStatus.Failed;
            run.Error = ex.Code.ToString();
            throw;
        }
        finally
        {
            run.FinishedAtUtc = clock.GetUtcNow();
            await runs.UpdateAsync(run, CancellationToken.None).ConfigureAwait(false);
        }
    }

    /// <summary>The reference sound's tempo (beats per minute), or null when it has no beat the app can find.</summary>
    private async Task<int?> TempoAsync(string file, string work, CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            throw new MusicGenerationException("The reference sound was not found: " + Path.GetFileName(file)) { Code = MusicFailure.Reference };
        }

        var samples = await audio.ReadMonoAsync(file, MusicLibraryRules.SampleRate, MusicLibraryRules.MaxAnalysisSeconds, work, cancellationToken)
            .ConfigureAwait(false) ?? throw new MusicGenerationException("The reference sound could not be read: " + Path.GetFileName(file)) { Code = MusicFailure.Reference };
        var grid = await Task.Run(() => BeatTracker.Analyze(samples, MusicLibraryRules.SampleRate), cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Music page: the reference sound's tempo is {Bpm}", grid is null ? "unknown" : grid.Bpm.ToString("0.0", CultureInfo.InvariantCulture));
        return grid is null ? null : (int)Math.Round(grid.Bpm);
    }
}
