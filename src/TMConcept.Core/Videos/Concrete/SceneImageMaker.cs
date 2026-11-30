using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Images;
using TMConcept.Core.Models;
using TMConcept.Core.Paths;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The scene images of a video run (S5 of the code layout report: moved out of <see cref="VideoPipeline"/> unchanged, shared by the images
/// step and the plan review). The prompts are written by the video code model, one prompt per scene with its number, checked and repaired
/// once (a cut-off answer keeps its complete prompts); generated images and their prompts are kept per concept until the video is made, so
/// a retry does not pay for them again. A failure of a chosen image step stops the video before the code call. 0.1.72: the prompt call also
/// gets each scene's narration sentence, the channel content, the content kind's image line and the palette (<see cref="IImagePromptContext"/>),
/// and for a video the app does not plan (no scene plan writes music hints) it also chooses the video's music (<see cref="VideoRun.MusicHint"/>).
/// </summary>
public sealed class SceneImageMaker(IEnumerable<IImageEngine> images, IChatClientFactory chats, ICostCalculator costs, IAppPaths paths, IGpuCoordinator gpu,
    QualityStep quality, Styles.IDrawStyleCatalog styles, Frames.IFrameShapeCatalog frames, IImagePromptContext imageContext,
    ILogger<SceneImageMaker> logger) : ISceneImageMaker
{
    /// <inheritdoc />
    public Task<(List<string> Names, IReadOnlyList<string> Prompts, SceneImageSet? Set)> MakeAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        return GuardAsync(async () =>
        {
            if (run.ImageModel is null)
            {
                return (new List<string>(), (IReadOnlyList<string>)[], (SceneImageSet?)null);
            }

            var set = await PlanAsync(run, cancellationToken).ConfigureAwait(false);
            var names = await DrawAsync(run, set, set.Prompts.Count, cancellationToken).ConfigureAwait(false);
            return (names, set.Prompts, (SceneImageSet?)set);
        });
    }

    /// <inheritdoc />
    public async Task<T> GuardAsync<T>(Func<Task<T>> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        try
        {
            return await work().ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not Providers.ProviderException and not VideoException)
        {
            logger.LogError(LogEvents.OnScreen, ex, "Scene images failed; the video is stopped");
            throw new VideoException(ex.Message, ex) { Code = ex is MemoryShortfallException ? "memory" : "images" };
        }
    }

    /// <inheritdoc />
    public async Task<SceneImageSet> PlanAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var job = run.Job;
        var imageModel = run.ImageModel ?? throw new InvalidOperationException("The run has no image model.");
        var (scenes, steps, id, width, height) = (run.Written, run.Steps, run.Id, run.Width, run.Height);
        var engine = images.FirstOrDefault(e => e.Code == imageModel.Model.Provider)
            ?? throw new VideoException($"{imageModel.Model.Provider} has no image engine.") { Code = "images" };
        var visuals = scenes.Select(s => s.Visual.Length > 0 ? s.Visual : s.Narration).ToList();

        // Prompts and images of this concept are kept until its video is made: a retry after a later failure reuses them.
        var drawStyle = job.Options.Settings?.DrawStyle;
        var choose = Chooses(drawStyle);
        var character = QualityRules.Reviews(job.Options.Settings);

        // 0.1.72: the music of a video the app does not plan is chosen by this call (the scene plan writes it otherwise).
        var music = run.Music is { Automatic: true } && !Plans.PlanDrawer.Draws(run.Engine.Dialect, job.Options.Settings);
        var extras = imageContext.For(job.Profile, scenes, job.Options.Settings, music);
        var cache = Path.Combine(SceneImageRoot(job.Concept.Id), CacheKey(job.Profile.Name, imageModel.Model, width, height, visuals, drawStyle, character, extras));
        Directory.CreateDirectory(cache);
        var promptFile = Path.Combine(cache, "prompts.txt");
        var styleFile = Path.Combine(cache, "style.txt");
        var musicFile = Path.Combine(cache, MusicFile);
        IReadOnlyList<string> prompts;
        if (File.Exists(promptFile) && (await File.ReadAllLinesAsync(promptFile, cancellationToken).ConfigureAwait(false)) is { } kept && kept.Length == visuals.Count)
        {
            prompts = kept;
            logger.LogInformation("Scene image prompts reused from an earlier attempt");
            if (choose && File.Exists(styleFile))
            {
                Choose(job.Options, await File.ReadAllTextAsync(styleFile, cancellationToken).ConfigureAwait(false));
            }

            if (music && File.Exists(musicFile))
            {
                run.MusicHint = ImagePromptBuilder.ReadMusic(await File.ReadAllTextAsync(musicFile, cancellationToken).ConfigureAwait(false));
            }
        }
        else
        {
            var (made, chosen, described, hint) = await ImagePromptsAsync(job, visuals, drawStyle, character, frames.Of(width, height).ImageLine, extras, steps, id,
                cancellationToken).ConfigureAwait(false);
            if (hint is not null)
            {
                run.MusicHint = hint;
                await File.WriteAllTextAsync(musicFile, new System.Text.Json.Nodes.JsonObject
                {
                    ["music"] = new System.Text.Json.Nodes.JsonObject { ["mood"] = hint.Mood, ["style"] = hint.Style, ["tempo"] = hint.Tempo },
                }.ToJsonString(),
                    cancellationToken).ConfigureAwait(false);
                logger.LogInformation("Music chosen with the image prompts: {Mood} {Style}, {Tempo} tempo", hint.Mood, hint.Style, hint.Tempo);
            }

            // F14 (0.1.50): the recurring character, described once, goes into every prompt the same way (and is kept for the character sheet).
            prompts = ImagePromptBuilder.WithCharacter(made, described);
            if (character)
            {
                await File.WriteAllTextAsync(Path.Combine(cache, CharacterFile), described, cancellationToken).ConfigureAwait(false);
            }

            await File.WriteAllLinesAsync(promptFile, prompts.Select(p => p.ReplaceLineEndings(" ")), cancellationToken).ConfigureAwait(false);
            if (choose)
            {
                await File.WriteAllTextAsync(styleFile, chosen, cancellationToken).ConfigureAwait(false);
                Choose(job.Options, chosen);
            }
        }

        return new SceneImageSet(engine, cache, prompts);
    }

    /// <inheritdoc />
    public async Task<List<string>> DrawAsync(VideoRun run, SceneImageSet set, int count, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(set);
        var imageModel = run.ImageModel ?? throw new InvalidOperationException("The run has no image model.");
        var (work, steps, id, width, height) = (run.Work, run.Steps, run.Id, run.Width, run.Height);
        var names = new List<string>();
        var prompts = set.Prompts;
        count = Math.Min(count, prompts.Count);
        steps.Report(VideoStepKind.Images, 0, done: 0, total: prompts.Count);

        // One graphics card lease for all the scene images (0.1.17): the prompt model's lease ended with its answer, so a local
        // prompt model is unloaded here before the image model takes the card, and no other page's local model comes in between.
        var lease = await gpu.AcquireAsync(imageModel.Model, cancellationToken).ConfigureAwait(false);
        await using var leaseScope = lease.ConfigureAwait(false);
        for (var i = 0; i < count; i++)
        {
            var file = Path.Combine(set.Cache, SceneImageName(i + 1));
            var kept = Path.Combine(SceneImageRoot(run.Job.Concept.Id), PictureFolder, PictureKey(imageModel.Model, width, height, prompts[i]) + ".png");
            if (!File.Exists(file) && File.Exists(kept))
            {
                // Review of 0.1.72: the same prompt in another prompt folder (the channel text, a narration or the music changed) is not paid again.
                File.Copy(kept, file, overwrite: true);
                logger.LogInformation("Scene image {Number} reused: its prompt was drawn before", i + 1);
            }

            if (!File.Exists(file))
            {
                var result = await set.Engine.GenerateAsync(new ImageRequest(prompts[i], width, height, file, imageModel), cancellationToken).ConfigureAwait(false);
                logger.LogInformation("Scene image {Number} of {Count} made with {Provider}/{Model}", i + 1, prompts.Count, imageModel.Model.Provider,
                    imageModel.Model.Id);
                steps.Spend(new VideoCost { VideoId = id, Step = PipelineSteps.Images, Usd = result.CostUsd, Exact = result.CostUsd == 0 });
                if (!File.Exists(file))
                {
                    throw new VideoException(string.Create(CultureInfo.InvariantCulture,
                        $"{imageModel.Model.Name} made no image file for scene {i + 1}.")) { Code = "images" };
                }

                Directory.CreateDirectory(Path.GetDirectoryName(kept)!);
                File.Copy(file, kept, overwrite: true);
            }

            Place(work, file, Path.GetFileName(file));
            names.Add(Path.GetFileName(file));
            steps.Report(VideoStepKind.Images, (i + 1.0) / prompts.Count, done: i + 1, total: prompts.Count);
        }

        return names;
    }

    /// <summary>The file name of scene <paramref name="number"/>'s image (in the cache, the project and its public/ folder).</summary>
    private static string SceneImageName(int number) => "scene-" + number.ToString(CultureInfo.InvariantCulture) + ".png";

    /// <summary>Copies a scene image where the engine looks for it: the project's public/ folder and its root.</summary>
    private static void Place(string work, string source, string name)
    {
        var publicFolder = Path.Combine(work, "project", "public");
        Directory.CreateDirectory(publicFolder);
        File.Copy(source, Path.Combine(publicFolder, name), overwrite: true);
        File.Copy(source, Path.Combine(work, "project", name), overwrite: true);
    }

    /// <inheritdoc />
    public async Task<List<string>> PlaceholdersAsync(VideoRun run, int count, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var (work, width, height) = (run.Work, run.Width, run.Height);
        var names = new List<string>();
        var file = Path.Combine(work, "placeholder.png");
        await PlaceholderImage.WriteAsync(file, width, height, cancellationToken).ConfigureAwait(false);
        for (var i = 0; i < count; i++)
        {
            names.Add(SceneImageName(i + 1));
            Place(work, file, names[^1]);
        }

        return names;
    }

    /// <summary>The recurring character's description in a concept's image cache (F14, 0.1.50; empty file: none).</summary>
    private const string CharacterFile = "character.txt";

    /// <summary>The character sheet in a concept's image cache (F14, 0.1.50; careful mode).</summary>
    private const string CharacterSheetFile = "character-sheet.png";

    /// <summary>The suffix of a scene picture kept aside while the careful mode makes it again (0.1.50).</summary>
    private const string KeptSuffix = ".kept";

    /// <inheritdoc />
    public async Task PicturesAsync(VideoRun run, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        var (imageModel, imageSet, reviewer, report) = (run.ImageModel, run.ImageSet, run.Reviewer, run.Report);
        var (work, steps, id, width, height) = (run.Work, run.Steps, run.Id, run.Width, run.Height);
        if (report.Mode == Styles.QualityMode.Fast || imageModel is null || imageSet is not { } set)
        {
            return;
        }

        // The described character goes into the report of both reviewing modes; only the careful one looks at the pictures.
        var characterFile = Path.Combine(set.Cache, CharacterFile);
        var character = File.Exists(characterFile)
            ? Text.TextClean.OneLine(await File.ReadAllTextAsync(characterFile, cancellationToken).ConfigureAwait(false), QualityLimits.CharacterMax)
            : string.Empty;
        report.Character = character;
        if (report.Mode != Styles.QualityMode.Careful || reviewer is null)
        {
            return;
        }

        var pictures = set.Prompts.Select((p, i) => new QualityPicture(i + 1, Path.Combine(set.Cache, SceneImageName(i + 1)), p)).Where(p => File.Exists(p.File)).ToList();
        var loop = imageModel.Model.RunsHere && reviewer.Model.RunsHere;

        async Task<string?> SheetAsync(CancellationToken token)
        {
            var file = Path.Combine(set.Cache, CharacterSheetFile);
            if (File.Exists(file))
            {
                return file;
            }

            try
            {
                var lease = await gpu.AcquireAsync(imageModel.Model, token).ConfigureAwait(false);
                await using var leaseScope = lease.ConfigureAwait(false);
                var result = await set.Engine.GenerateAsync(new ImageRequest(QualityPrompt.CharacterSheet(character), width, height, file, imageModel), token)
                    .ConfigureAwait(false);
                steps.Spend(new VideoCost { VideoId = id, Step = PipelineSteps.CharacterSheetCost, Usd = result.CostUsd, Exact = result.CostUsd == 0 });
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
            {
                logger.LogWarning(LogEvents.OnScreen, "The character sheet could not be drawn ({Error}); the pictures are not compared with it", ex.Message);
                return null;
            }

            return File.Exists(file) ? file : null;
        }

        async Task<IReadOnlyList<int>> RedrawAsync(IReadOnlyList<QualityFinding> findings, CancellationToken token)
        {
            // The faulty pictures are made again from their prompt and what was wrong with them; the others stay in the cache.
            var scenes = QualityRules.Scenes(findings).Where(s => s >= 1 && s <= set.Prompts.Count).ToList();
            var prompts = set.Prompts.ToList();
            foreach (var scene in scenes)
            {
                // The old picture is kept aside until the new one is made: a failed redraw puts it back (the quality step skips the round).
                var file = Path.Combine(set.Cache, SceneImageName(scene));
                if (File.Exists(file))
                {
                    File.Move(file, file + KeptSuffix, overwrite: true);
                }

                prompts[scene - 1] = prompts[scene - 1].TrimEnd() + " Avoid: " + string.Join("; ", findings.Where(f => f.Scene == scene).Select(f => f.Problem));
            }

            try
            {
                await GuardAsync(() => DrawAsync(run, set with { Prompts = prompts }, prompts.Count, token))
                    .ConfigureAwait(false);
            }
            finally
            {
                foreach (var scene in scenes)
                {
                    var file = Path.Combine(set.Cache, SceneImageName(scene));
                    if (File.Exists(file))
                    {
                        File.Delete(file + KeptSuffix);
                    }
                    else if (File.Exists(file + KeptSuffix))
                    {
                        File.Move(file + KeptSuffix, file);
                    }
                }
            }

            logger.LogInformation(LogEvents.OnScreen, "Quality check: the pictures of scenes {Scenes} were made again", string.Join(", ", scenes));
            return scenes;
        }

        await quality.PicturesAsync(new PictureQualityJob(reviewer, loop, pictures, set.Prompts.Count, character, character.Length > 0 ? SheetAsync : null,
            RedrawAsync, steps, id, report), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// The scene image prompts from the video code model (one model less to choose), one per scene with its number (20 Nov 2026). An answer
    /// without one readable prompt is asked again as it was (at most twice, <see cref="JsonAnswerRetry"/>); an answer that does not fit the
    /// scenes (<see cref="ImagePromptBuilder.Check"/>: the count, a scene without a prompt, a wrong number, an empty prompt) gets ONE repair
    /// request with those findings, and when that does not fit either the video stops with them ("images"). A cut-off answer keeps its
    /// complete items and goes to the same check. Every call is paid and counted. 0.1.32: a video whose look has no style
    /// (<see cref="Styles.DrawStyle.Auto"/>) lets this call choose one; the second value is the chosen preset's key or the model's own words
    /// (empty otherwise; a repair answer that names one replaces the first).
    /// </summary>
    private async Task<(IReadOnlyList<string> Prompts, string Style, string Character, TMConcept.Core.Music.MusicHint? Music)> ImagePromptsAsync(VideoJob job,
        IReadOnlyList<string> visuals, Styles.DrawStyle? drawStyle, bool character, string frame, ImagePromptExtras extras, VideoStepProgress steps, Guid id,
        CancellationToken cancellationToken)
    {
        var promptModel = job.CodeModel;
        var choose = Chooses(drawStyle);
        var chat = chats.Create(promptModel.Model, promptModel.Key.Secret);
        async Task<string> AskAsync(string user, CancellationToken token)
        {
            try
            {
                var answer = await chat.SendAsync(new ChatRequest(ImagePromptBuilder.System, user, Schema: ImagePromptBuilder.Schema(choose, character, extras.Music),
                    MaxOutputTokens: ImagePromptBuilder.OutputTokens(visuals.Count),
                    Effort: promptModel.Effort), token).ConfigureAwait(false);
                steps.Spend(new VideoCost
                {
                    VideoId = id,
                    Step = PipelineSteps.ImagePromptCost,
                    Usd = costs.Exact(promptModel.Model, answer.Usage, answer.ReportedCostUsd),
                    Exact = true,
                });
                return answer.Text;
            }
            catch (Providers.ProviderException ex) when (ex.Code is "truncated" or "incomplete")
            {
                // Letting a cut answer go up named the video code as cut off, a step that never ran (the 0.1.16 review).
                logger.LogWarning("The image prompt answer was cut off ({Code}); its complete prompts go to the check", ex.Code);
                if (ex.ChargedUsage is { } charged)
                {
                    steps.Spend(new VideoCost { VideoId = id, Step = PipelineSteps.ImagePromptCost, Usd = costs.Exact(promptModel.Model, charged), Exact = true });
                }

                return ex.PartialText;
            }
            catch (Providers.ProviderException ex) when (ex.ChargedUsage is { } charged)
            {
                steps.Spend(new VideoCost { VideoId = id, Step = PipelineSteps.ImagePromptCost, Usd = costs.Exact(promptModel.Model, charged), Exact = true });
                throw;
            }
        }

        var first = await JsonAnswerRetry.RunAsync("Scene image prompts", async (_, token) =>
        {
            var text = await AskAsync(ImagePromptBuilder.User(job.Profile.Name, visuals, drawStyle, character, frame, extras), token).ConfigureAwait(false);
            return ImagePromptBuilder.Read(text).Count > 0 ? new[] { text } : null;
        }, logger, cancellationToken).ConfigureAwait(false);
        var items = ImagePromptBuilder.Read(first[0]);
        var style = choose ? StyleWords(first[0]) : string.Empty;
        var described = character ? ImagePromptBuilder.ReadCharacter(first[0]) : string.Empty;
        var hint = extras.Music ? ImagePromptBuilder.ReadMusic(first[0]) : null;
        var problems = ImagePromptBuilder.Check(items, visuals.Count);
        if (problems.Count > 0)
        {
            logger.LogWarning("The image prompts do not fit the {Count} scenes ({Problems}); asking for one repair", visuals.Count, string.Join("; ", problems));
            var repaired = await AskAsync(ImagePromptBuilder.Repair(job.Profile.Name, visuals, drawStyle, problems, character, frame, extras), cancellationToken).ConfigureAwait(false);
            if (extras.Music && ImagePromptBuilder.ReadMusic(repaired) is { } repairedMusic)
            {
                hint = repairedMusic;
            }

            items = ImagePromptBuilder.Read(repaired);
            if (choose && StyleWords(repaired) is { Length: > 0 } again)
            {
                style = again;
            }

            if (character && ImagePromptBuilder.ReadCharacter(repaired) is { Length: > 0 } person)
            {
                described = person;
            }

            problems = ImagePromptBuilder.Check(items, visuals.Count);
            if (problems.Count > 0)
            {
                logger.LogError(LogEvents.OnScreen, "The image prompts still do not fit the scenes after the repair ({Problems}); the video is stopped",
                    string.Join("; ", problems));
                throw new VideoException("The image prompts still did not fit the scenes after one repair: " + string.Join("; ", problems)) { Code = "images" };
            }
        }

        logger.LogInformation("Scene image prompts: {Count}, one per scene{Character}", items.Count,
            described.Length > 0 ? ", with a recurring character" : string.Empty);
        return (ImagePromptBuilder.Prompts(items, visuals.Count), style, described, hint);
    }

    /// <summary>The style an answer chose: a preset's key, or the model's own words.</summary>
    private string StyleWords(string answer)
    {
        var (preset, words) = ImagePromptBuilder.ReadStyle(answer);
        return preset is { } chosen ? styles.Of(chosen).Key : words;
    }

    /// <summary>Whether the image prompt call chooses the style of this video (S7: a style chosen per video, "AI chooses").</summary>
    private bool Chooses(Styles.DrawStyle? drawStyle) => drawStyle is { } style && styles.Of(style).ChosenPerVideo;

    /// <summary>
    /// Keeps the style chosen for a video whose look has none with this video's settings (0.1.32; S1: as the run's own result,
    /// <see cref="Styles.RunLook"/>, the profile's choice is not changed): a preset's key becomes the video's drawing style (so the code gets its
    /// drawing, craft and texture), the model's own words its described style. Nothing chosen leaves the look on Auto (the code then chooses).
    /// </summary>
    private void Choose(VideoOptions options, string chosen)
    {
        if (options.Settings is not { } settings || chosen.Trim().Length == 0)
        {
            return;
        }

        if (styles.FindKey(chosen) is { } preset)
        {
            options.Settings = settings.WithRun(new Styles.RunLook { Preset = preset.Style });
            logger.LogInformation("The style chosen for this video: {Style}", preset.Key);
        }
        else
        {
            var words = Text.TextClean.OneLine(chosen, ImagePromptBuilder.StyleMax);
            options.Settings = settings.WithRun(new Styles.RunLook { Words = words });
            logger.LogInformation("The style chosen for this video: its own description ({Length} characters)", words.Length);
        }
    }

    /// <summary>The kept music choice of an unplanned video next to its kept prompts (0.1.72).</summary>
    private const string MusicFile = "music.json";

    /// <summary>The folder of a concept's pictures kept by their prompt, next to the prompt folders (review of 0.1.72).</summary>
    private const string PictureFolder = "by-prompt";

    /// <summary>The key of one picture: the image model, the size and the exact prompt it was drawn from.</summary>
    private static string PictureKey(CatalogModel model, int width, int height, string prompt)
    {
        var text = string.Join('\n', model.Provider, model.Id, width.ToString(CultureInfo.InvariantCulture), height.ToString(CultureInfo.InvariantCulture),
            prompt.ReplaceLineEndings(" "));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
    }

    private string SceneImageRoot(Guid conceptId) => VideoPipeline.SceneImageFolder(paths.WorkDirectory, conceptId);

    /// <summary>
    /// The key of a concept's kept image prompts: another channel, model, size, scene text, the video's drawing style or prompt format
    /// (<see cref="ImagePromptBuilder.Version"/>) makes new ones. A scene's picture is also kept by its prompt (<see cref="PictureKey"/>).
    /// </summary>
    private static string CacheKey(string channel, CatalogModel model, int width, int height, IReadOnlyList<string> visuals, Styles.DrawStyle? drawStyle,
        bool character, ImagePromptExtras extras)
    {
        var parts = new[] { "prompts:" + ImagePromptBuilder.Version, channel, model.Provider, model.Id, width.ToString(CultureInfo.InvariantCulture),
            height.ToString(CultureInfo.InvariantCulture) }.Concat(visuals);
        if (drawStyle is { } style)
        {
            parts = parts.Append("style:" + RenderStyleBuilder.Name(style));
        }

        if (character)
        {
            // F14 (0.1.50): prompts with a character description are other prompts (a Fast template's key is unchanged).
            parts = parts.Append("character");
        }

        // 0.1.72: another channel content, kind, palette or narration makes other prompts. The music choice is not part of it (it does not
        // change a picture): kept prompts without a music.json leave the video on its default music. The pictures are kept by their own
        // prompt (DrawAsync), so new prompts that come out the same are not drawn and paid again.
        parts = parts.Append("extras:" + extras.Channel + "|" + extras.Kind + "|" + extras.Look + "|" + extras.Palette).Concat(extras.Narration);
        var text = string.Join('\n', parts);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
    }
}
