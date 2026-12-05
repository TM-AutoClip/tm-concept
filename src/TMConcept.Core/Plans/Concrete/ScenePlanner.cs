using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Pipeline;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Plans;

/// <summary>
/// Writes the plans of a video drawn by the app (0.1.33): one paid call to the video code model (<see cref="IPlanPrompt"/>; an
/// unreadable answer is asked again as it was, an answer that does not fit the scenes or breaks a plan rule (<see cref="IPlanReader.Rules"/>,
/// 0.1.41) gets ONE repair request), cleaned
/// (<see cref="IPlanReader"/>); then, when an image points model is chosen, every image scene's points are placed where that model sees them
/// (<see cref="ImagePointPrompt"/>, one call per picture, a failure keeps the plan's guesses); then the beats are timed from the spoken
/// sentences (<see cref="PlanTiming"/>). The transitions, eases and drifts are settled without a call (<see cref="PlanMotion"/>, 0.1.42). A plan that still does not fit after the repair is used as far as it goes: a scene without a plan
/// shows its picture or its title (never a stopped video for an overlay). Every call is counted. Release 4: a long video is planned in parts
/// (<see cref="PlanParts"/>, one call each with the same cached system text and its own repair); the parts' plans are joined before the
/// transitions and the timing, and the answers are kept as one text, so a previewed plan is planned again part by part (a part without a
/// note costs nothing).
/// </summary>
public sealed class ScenePlanner(IChatClientFactory chats, ICostCalculator costs, IPlanPrompt prompt, IPlanReader reader,
    Scenes.ITransitionCatalog transitions, IJsonAnswerRetry retry, ILogger<ScenePlanner> logger) : IScenePlanner
{
    /// <summary>Plans every scene of <paramref name="request"/>'s input (sets <see cref="Render.RenderScene.Plan"/>); returns the scenes without a plan of their own.</summary>
    public async Task<int> PlanAsync(PlanRequest request, IVideoStepProgress steps, CancellationToken cancellationToken) =>
        (await DraftAsync(request, steps, cancellationToken).ConfigureAwait(false)).Missing;

    /// <summary>
    /// The same as <see cref="PlanAsync"/>, with the answer the plan was read from (F10, 0.1.49: a previewed plan is planned again from it and
    /// the user's notes, <see cref="PlanRequest.Notes"/>).
    /// </summary>
    public async Task<(int Missing, string Answer)> DraftAsync(PlanRequest request, IVideoStepProgress steps, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(steps);
        var input = request.Input;
        var scenes = input.Scenes.Select((s, i) =>
        {
            var spans = i < request.Spans.Count ? request.Spans[i] : null;
            var prompt = s.Image.Length == 0 ? string.Empty : request.ImagePrompts.ElementAtOrDefault(i) is { Length: > 0 } p ? p : s.Visual;
            return new PlanScene(s.Number, s.DurationSeconds, s.Visual, PlanTiming.Sentences(s.Caption, spans), prompt);
        }).ToList();
        var pictures = input.Scenes.Select(s => s.Image.Length > 0).ToList();
        var context = prompt.ContextOf(request.Style, request.MusicHints, input.Width, input.Height, request.ContentKind, request.TargetSeconds, request.MusicGuide);
        var system = prompt.System(context);

        // Release 4: a long video is planned in parts of about a short video's scene count (one call each, the same cached system text), so
        // no answer is cut at the output budget; a short video is one part, planned exactly as before.
        var parts = PlanParts.Of(scenes.Count, context.Length?.PlanScenesPerCall ?? scenes.Count);
        var kept = request.Notes is { Count: > 0 } ? PlanParts.Answers(request.Previous, parts.Count) : [];
        if (parts.Count > 1)
        {
            logger.LogInformation("The scene plan of {Scenes} scenes is made in {Parts} parts ({Sizes})", scenes.Count, parts.Count,
                string.Join(" + ", parts.Select(p => p.Count)));
        }

        var model = request.CodeModel;
        var chat = chats.Create(model.Model, model.Key.Secret);
        var cleaned = new List<PlanItem>(scenes.Count);
        var answers = new List<string>(parts.Count);
        var missing = 0;
        steps.Report(VideoStepKind.Code, 0.2);
        foreach (var part in parts)
        {
            // A kept text of another part count (it cannot happen for the same input) gives no part its old plan: the part is planned anew.
            var previous = parts.Count == 1 ? request.Previous : kept.Count == parts.Count ? kept[part.Number - 1] : string.Empty;
            var (items, answer, partMissing) = await PartAsync(new PlanCall(chat, model, request, steps, context, system), scenes, pictures, part, previous,
                cancellationToken).ConfigureAwait(false);
            foreach (var item in items)
            {
                item.Scene += part.Start;
            }

            cleaned.AddRange(items);
            answers.Add(answer);
            missing += partMissing;
            steps.Report(VideoStepKind.Code, 0.2 + (0.5 * part.Number / parts.Count));
        }

        if (missing > 0)
        {
            logger.LogWarning("{Missing} of {Count} scenes have no plan; they show their picture or their title", missing, scenes.Count);
        }

        PlanMotion.Apply(cleaned, input.Scenes.Select(s => s.Transition).ToList(), context.Tempo, transitions, context.StyleFamilies, context.Target);
        steps.Report(VideoStepKind.Code, 0.7);
        if (request.PointsModel is { } points)
        {
            await PointsAsync(request, points, cleaned.Select(c => (RenderPlan?)c.Plan).ToList(), steps, cancellationToken).ConfigureAwait(false);
        }

        for (var i = 0; i < input.Scenes.Count; i++)
        {
            var scene = input.Scenes[i];
            var plan = cleaned[i].Plan;
            var spans = i < request.Spans.Count ? request.Spans[i] : null;
            PlanTiming.Apply(plan, scene.StartSeconds, scene.DurationSeconds, PlanTiming.Starts(scenes[i].Sentences, spans, scene.DurationSeconds));
            scene.Plan = plan;
        }

        if (request.MusicHints)
        {
            logger.LogInformation("Scene plan music: {Hints}", string.Join(", ", cleaned.Select(c => c.Plan.Music is { } m
                ? m.Mood + "/" + m.Style + "/" + m.Tempo + (m.Start ? " start" : string.Empty) + (m.End ? " end" : string.Empty) : "-")));
            if (cleaned.Select(c => c.Plan.Music?.Piece).FirstOrDefault(p => p is not null) is { } piece)
            {
                // Music 4: the whole piece the code model asked after its music model's guide (only the app's words are kept).
                logger.LogInformation("Scene plan music piece: {Genre}; moods {Moods}; instruments {Instruments}; {Bpm} bpm; key {Key}; structure {Structure}",
                    piece.Genre, string.Join("/", piece.Moods), string.Join("/", piece.Instruments), piece.Bpm ?? 0, piece.Key, piece.Structure);
            }
        }

        logger.LogInformation("Scene plan: {Bases}; {Beats} beats; transitions {Transitions}", string.Join(", ", cleaned.GroupBy(c => c.Plan.Base).Select(g => g.Key + " " + g.Count())),
            cleaned.Sum(c => c.Plan.Beats.Count), string.Join(", ", cleaned.Skip(1).Select(c => c.Plan.Transition.Length > 0 ? c.Plan.Transition : "-")));
        return (missing, string.Join(PlanParts.Separator, answers));
    }

    /// <summary>
    /// One part of the plan (the whole video when it has one part): its scenes numbered from 1, the call (an unreadable answer asked again as
    /// it was, the structure and the plan rules sharing the single repair), the user's notes of these scenes when a previewed plan is planned
    /// again (release 4: a part without a note keeps its kept answer, no call), and the part's cleaned plans, numbered from 1 in the part.
    /// </summary>
    private async Task<(IReadOnlyList<PlanItem> Items, string Answer, int Missing)> PartAsync(PlanCall call, IReadOnlyList<PlanScene> all,
        IReadOnlyList<bool> allPictures, PlanPart part, string previous, CancellationToken cancellationToken)
    {
        var request = call.Request;
        var context = call.Context;
        var input = request.Input;
        var scenes = all.Skip(part.Start).Take(part.Count).Select((s, i) => s with { Number = i + 1 }).ToList();
        var pictures = allPictures.Skip(part.Start).Take(part.Count).ToList();
        var user = prompt.User(input.Title, input.Language, request.Style, scenes, part);
        var notes = (request.Notes ?? []).Where(n => n.Scene >= part.First && n.Scene <= part.Last)
            .Select(n => n with { Scene = n.Scene - part.Start }).ToList();
        if (request.Notes is { Count: > 0 } && notes.Count == 0 && reader.Read(previous) is { Count: > 0 } unchanged)
        {
            // A previewed part without a note stays as the user saw it: no call (one part = the whole video, which always has a note here).
            return (reader.Clean(unchanged, scenes.Select(s => s.Sentences.Count).ToList(), pictures, context.TextBottom), previous,
                Enumerable.Range(1, scenes.Count).Count(n => unchanged.All(i => i.Scene != n)));
        }

        if (notes.Count > 0)
        {
            // F10: all the notes of a preview (of this part) go into this one call, with the plan they are about.
            user = prompt.Revise(user, previous, notes);
            logger.LogInformation("The scene plan is made again with {Count} notes of the user", notes.Count);
        }

        var first = await retry.RunAsync("Scene plan", async (_, token) =>
        {
            var text = await AskAsync(call, user, token).ConfigureAwait(false);
            return new JsonAttempt<string[]>(reader.Read(text).Count > 0 ? [text] : null, text);
        }, logger, cancellationToken).ConfigureAwait(false);
        var items = reader.Read(first[0]);
        var answer = first[0];

        // The structure and the plan rules (0.1.41) share the single repair; a repair that still breaks a rule is used as far as it goes.
        var check = new PlanCheck(scenes, pictures, request.Subtitles, context.Tempo, context.Motion, context.Target, context.TextBottom);
        var problems = reader.Problems(items, check);
        if (problems.Count > 0)
        {
            logger.LogWarning("The scene plan does not fit the {Count} scenes or the plan rules ({Problems}); asking for one repair", scenes.Count,
                string.Join("; ", problems));
            var repairText = await AskAsync(call, prompt.Repair(user, problems), cancellationToken).ConfigureAwait(false);
            var repaired = (Items: reader.Read(repairText), Text: repairText);
            if (reader.Better(repaired.Items, items, check))
            {
                items = repaired.Items;
                answer = repaired.Text;
                var left = reader.Problems(items, check);
                if (left.Count > 0)
                {
                    logger.LogInformation("The repaired scene plan still has {Count} findings ({Problems}); it is used as far as it goes", left.Count,
                        string.Join("; ", left));
                }
            }
        }

        var missing = Enumerable.Range(1, scenes.Count).Count(n => items.All(i => i.Scene != n));
        return (reader.Clean(items, scenes.Select(s => s.Sentences.Count).ToList(), pictures, context.TextBottom), answer, missing);
    }

    /// <summary>One paid plan call (a cut-off answer gives its complete scenes; whatever was charged is counted).</summary>
    private async Task<string> AskAsync(PlanCall call, string text, CancellationToken token)
    {
        var request = call.Request;
        var model = call.Model;
        try
        {
            var answer = await call.Chat.SendAsync(new ChatRequest(call.System, text, CacheSystem: true, Schema: prompt.Schema(request.MusicHints, request.MusicGuide),
                MaxOutputTokens: PlanLimits.OutputTokens, Effort: model.Effort, Stream: true), token).ConfigureAwait(false);
            Spend(call.Steps, request.VideoId, PipelineSteps.ScenePlanCost, model, answer.Usage, answer.ReportedCostUsd);
            return answer.Text;
        }
        catch (Providers.ProviderException ex) when (ex.IsTruncated)
        {
            logger.LogWarning("The scene plan answer was cut off ({Code}); its complete scenes are used", ex.Code);
            if (ex.ChargedUsage is { } charged)
            {
                Spend(call.Steps, request.VideoId, PipelineSteps.ScenePlanCost, model, charged, null);
            }

            return ex.PartialText;
        }
        catch (Providers.ProviderException ex) when (ex.ChargedUsage is { } charged)
        {
            Spend(call.Steps, request.VideoId, PipelineSteps.ScenePlanCost, model, charged, null);
            throw;
        }
    }

    /// <summary>
    /// F10 (0.1.49): the image points of a plan made before its images (a previewed plan; <see cref="Render.RenderScene.Plan"/> is set), placed
    /// now that the images are there; nothing without an image points model. The plan's timing is not changed (the points are places, not times).
    /// </summary>
    public Task PlaceAsync(PlanRequest request, IVideoStepProgress steps, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(steps);
        return request.PointsModel is { } points
            ? PointsAsync(request, points, request.Input.Scenes.Select(s => s.Plan).ToList(), steps, cancellationToken)
            : Task.CompletedTask;
    }

    /// <summary>Places the image scenes' points where the image points model sees them (one call per picture; a failure keeps the guesses).</summary>
    private async Task PointsAsync(PlanRequest request, ResolvedModel model, IReadOnlyList<RenderPlan?> plans, IVideoStepProgress steps,
        CancellationToken cancellationToken)
    {
        var chat = chats.Create(model.Model, model.Key.Secret);
        var placed = 0;
        for (var i = 0; i < plans.Count && i < request.Input.Scenes.Count; i++)
        {
            if (plans[i] is not { } plan)
            {
                continue;
            }

            var anchors = plan.Anchors.Where(a => a.Find.Length > 0 && a.X is not null).ToList();
            var file = Path.Combine(request.ProjectFolder, request.Input.Scenes[i].Image);
            if (plan.Base != PlanBases.Image || anchors.Count == 0 || request.Input.Scenes[i].Image.Length == 0 || !File.Exists(file))
            {
                continue;
            }

            try
            {
                var bytes = await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false);
                var mime = Path.GetExtension(file).Equals(".jpg", StringComparison.OrdinalIgnoreCase) ? "image/jpeg" : "image/png";
                var answer = await chat.SendAsync(new ChatRequest(ImagePointPrompt.System, ImagePointPrompt.User(anchors), Schema: ImagePointPrompt.Schema(),
                    MaxOutputTokens: 1500, Effort: model.Effort, Images: [new ImagePart(bytes, mime, ImageRole.Content)]), cancellationToken).ConfigureAwait(false);
                Spend(steps, request.VideoId, PipelineSteps.ImagePoints, model, answer.Usage, answer.ReportedCostUsd);
                placed += ImagePointPrompt.Apply(anchors, answer.Text);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (ex is Providers.ProviderException { ChargedUsage: { } charged })
                {
                    Spend(steps, request.VideoId, PipelineSteps.ImagePoints, model, charged, null);
                }

                logger.LogWarning("Scene {Number}'s image points could not be found ({Error}); the plan's guesses are kept", i + 1, ex.Message);
            }
        }

        logger.LogInformation("Image points: {Placed} placed by {Provider}/{Model}", placed, model.Model.Provider, model.Model.Id);
    }

    private void Spend(IVideoStepProgress steps, Guid id, string step, ResolvedModel model, ChatUsage usage, decimal? reported) =>
        steps.Spend(new VideoCost { VideoId = id, Step = step, Usd = costs.Exact(model.Model, usage, reported), Exact = true });
}
