using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.ConceptTypes;
using TMConcept.Core.Costs;
using TMConcept.Core.Documents;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Interest;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.PromptStyles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;

namespace TMConcept.Core.Concepts;

/// <summary>
/// Concept generation. Estimate (no network): prompt tokens from the text; output = count × the profile's measured average ± 15 % (the
/// measured tokens already include thinking), or before the first run count × the size expected from the target length × the thinking
/// share of the chosen effort (<see cref="IConceptOutputBudget.ThinkingShare"/>); a batch never costs more output than its max_tokens.
/// Generate: batches as large as fit the batch's max_tokens at the high end of that output (<see cref="IConceptRunPlanner.BatchSizeAsync(Profile, Models.CatalogModel, string, CancellationToken)"/>, 20 at most; 0.1.7
/// sent 20 whatever the length and effort, so a long Turkish profile at effort high was cut off after about eight); before every batch the profile's past is read again (<see cref="IPromptMemorySource"/>; so a batch also avoids the
/// concepts of the previous batches; it is in the user part, so the cached system part stays the same for the whole run), the answer is parsed, the local
/// duplicate check throws away duplicates and marks similar ones, the batch is saved at once and the run row is updated with the exact
/// cost. Every batch asks for <see cref="IConceptOutputBudget.MaxOutputTokens"/> (the model's limit, at most 64 000) and logs it. A batch
/// cut off at max_tokens keeps every complete concept before the cut (they were paid for) and then ends the run with "truncated"; no
/// extra batch is started on its own (the page asks the user, with the estimate, before paying again). Cancel or an error keeps the finished batches. No automatic extra batch is made for thrown-away duplicates: the result
/// tells how many are missing. What is written comes from the <see cref="ConceptBrief"/> alone (0.1.13): a <see cref="TopicBrief"/> gives
/// one concept per ticked topic, in order, each batch its own slice and no extra request; an <see cref="IdeaBrief"/> gives its count and its
/// idea as the extra request, never topics. Every batch reports the topics that got a concept (<see cref="ConceptBatch.TopicsMade"/>).
/// 20 Nov 2026: every concept of a batch goes through <see cref="Scenes.ISceneFormat.Check"/> before the duplicate check; the ones that fail get ONE
/// repair request together, with their concrete findings (<see cref="IConceptPrompts.BuildRepair"/>, paid and counted like the batch;
/// its answers are matched to the concepts by title, <see cref="ConceptRepairMatch"/>). A
/// concept that still fails is kept (it was paid for) and counted in <see cref="ConceptRunResult.ScenesMissing"/>: the page warns, and
/// approving it asks first.
/// 0.1.72 (report "concept-konu-istem-yatay" §4): every prompt carries the profile's content kind and the model's prompt mode
/// (<see cref="IPromptGuidance"/>); a small model on this computer writes at most <see cref="PromptGuide.MaxConceptsPerCall"/> concepts per call
/// with the short prompt, and every concept keeps the version of the prompt that wrote it (<see cref="Concept.PromptVersion"/>).
/// Release 3 (report "concept-konu-istem-yatay" §1-§3): a topic may give 1-3 concepts (<see cref="ConceptBrief.Slots"/>); every concept keeps
/// its topic (<see cref="Concept.Topic"/>) and its concept type (<see cref="Concept.ConceptType"/>: the brief's, or the one the model answered
/// when it is a known type). The duplicate check never throws a concept away for being close to a retryable concept (written, no video:
/// <see cref="TopicHistory.Soft"/>) or to a sibling of the same topic: it is kept as "similar". When the model picks the types, the prompt
/// carries the channel's liked tellings (<see cref="IInterestReader"/>).
/// </summary>
/// <remarks>
/// 0.1.88 (big classes 3): this class runs the batches and hands each part of the work to its own part, each bound to an interface and made by
/// the container: the plan and estimates (<see cref="IConceptRunPlanner"/>), a batch's prompt (<see cref="IConceptBatchPrompt"/>, the prompt
/// files <see cref="IConceptPrompts"/>), the call and its reading (<see cref="IConceptBatchCall"/>), the scene repair
/// (<see cref="IConceptSceneRepair"/>), the duplicate check (<see cref="IConceptDuplicateSift"/>) and the charge of every call
/// (<see cref="IConceptRunCharge"/>). Until then it held all of them (740 lines).
/// </remarks>
public sealed class ConceptGenerator(IConceptStore concepts, IRunStore runs, IChatClientFactory chats, IPromptMemorySource memory, IEmbeddingStore embeddings,
    TimeProvider clock, Scenes.ISceneFormat format, ITopicHistorySource topicHistory, IConceptTypeCatalog conceptTypes, IInterestReader interest,
    IConceptResponseParser responseParser, IConceptRunPlanner planner, IConceptBatchPrompt prompts, IConceptBatchCall call, IConceptSceneRepair repair,
    IConceptDuplicateSift sift, ILogger<ConceptGenerator> logger) : IConceptGenerator
{
    /// <inheritdoc />
    public IConceptSource SourceOf(ConceptBrief brief) => planner.SourceOf(brief);

    /// <inheritdoc />
    public Task<CostEstimate> EstimateAsync(Profile profile, ConceptBrief brief, string focus, Models.CatalogModel model, string effort,
        CancellationToken cancellationToken) =>
        planner.EstimateAsync(profile, brief, focus, model, effort, cancellationToken);

    /// <inheritdoc />
    public Task<(CostEstimate Estimate, int Backfill)> EstimateEmbeddingAsync(Profile profile, Models.CatalogModel model, int count,
        CancellationToken cancellationToken, int batchSize = ConceptLimits.BatchSize) =>
        planner.EstimateEmbeddingAsync(profile, model, count, cancellationToken, batchSize);

    /// <inheritdoc />
    public Task<int> BatchSizeAsync(Profile profile, Models.CatalogModel model, string effort, CancellationToken cancellationToken) =>
        planner.BatchSizeAsync(profile, model, effort, cancellationToken);

    /// <inheritdoc />
    public Task<int> BatchSizeAsync(Profile profile, ConceptBrief brief, Models.CatalogModel model, string effort, CancellationToken cancellationToken) =>
        planner.BatchSizeAsync(profile, brief, model, effort, cancellationToken);

    /// <summary>
    /// Generates in batches; <paramref name="progress"/> gets every saved batch, <paramref name="live"/> the steps of each batch's model call
    /// (sent, thinking, writing with the complete concepts so far, done).
    /// </summary>
    public async Task<ConceptRunResult> GenerateAsync(ConceptRequest request, IProgress<ConceptBatch>? progress, IProgress<ConceptCallProgress>? live,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var profile = request.Profile;
        var brief = request.Brief;
        var count = brief.Count;
        var source = planner.SourceOf(brief);
        var estimate = await planner.EstimateAsync(profile, brief, request.Focus, request.Model.Model, request.Model.Effort, cancellationToken)
            .ConfigureAwait(false);
        var run = new Run
        {
            ProfileId = profile.Id,
            Kind = RunKind.Concepts,
            Provider = request.Model.Model.Provider,
            Model = request.Model.Model.Id,
            KeyLabel = request.Model.Key.Label,
            Requested = count,
            ExtraPrompt = brief.ExtraPrompt,
            EstimateMinUsd = estimate.MinUsd,
            EstimateMaxUsd = estimate.MaxUsd,
            CostExact = true,
            StartedAtUtc = clock.GetUtcNow(),
        };
        await runs.AddAsync(run, CancellationToken.None).ConfigureAwait(false);
        logger.LogInformation("Concept run {Run}: {Count} concepts with {Provider}/{Model} from the {Source} source{Topics}", run.Id, count, run.Provider,
            run.Model, source.Kind, brief.Topics(0, count) is { Count: > 0 } ? ", one per topic" : string.Empty);

        var client = chats.Create(request.Model.Model, request.Model.Key.Secret);
        var accepted = new List<Concept>();
        var rejected = 0;
        var problems = 0;
        var sizes = ConceptRunPlanner.Batches(count, await planner.BatchSizeAsync(profile, brief, request.Model.Model, request.Model.Effort, cancellationToken)
            .ConfigureAwait(false)).ToList();
        var (outputPerConcept, outputBand) = await planner.OutputPerConceptAsync(profile, request.Model.Model, request.Model.Effort, cancellationToken).ConfigureAwait(false);
        var errorCode = string.Empty;
        var errorDetail = string.Empty;
        var semanticSkipped = 0;
        var scenesMissing = 0;
        var label = responseParser.SceneLabel(profile.ContentLanguage);
        var guide = prompts.Guide(profile, request.Model.Model);

        // Plan 0.1.90: a concept is written in the direction of the job it is written for (no concept yet: the profile's last chosen one)
        // and keeps it with its length, so its video is made in that direction whatever the profile chooses later. Read once, from the
        // run's guide (the same job shape its prompt was built with), and used for the log, the scene check and the saved concepts.
        var written = (guide.Frame.Format, guide.Seconds);
        var types = prompts.Types(profile, brief);
        var channel = await interest.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("Concept run {Run}: content kind {Kind}, {Style} prompts, concept type {Type}, {PerTopic} per topic", run.Id, guide.KindKey,
            guide.StyleKey, types.ChosenId.Length > 0 ? types.ChosenId : "model's choice", brief is TopicBrief topicBrief ? topicBrief.PerTopic : 1);

        // The offset of the next batch's topic slice. Concepts come back in topic order, so of a cut or short answer the first ones of the
        // slice got a concept; a concept thrown away as a duplicate still counts: its topic is among the concepts.
        var topicsDone = 0;

        // The passages earlier batches of this run sent: the next batch gets other ones first.
        var sent = new HashSet<Guid>();
        try
        {
            for (var index = 0; index < sizes.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                // Plan 0.1.92: the duplicate check, the prompt memory and the topic memory hold the direction the concepts are written in,
                // fixed at the run's start (a direction chosen on the pages during the run does not change its later batches).
                var subjects = await concepts.HistoryAsync(profile.Id, written.Format, cancellationToken).ConfigureAwait(false);
                var past = await memory.ReadAsync(profile, written.Format, cancellationToken).ConfigureAwait(false);
                var topics = await topicHistory.ReadAsync(profile, written.Format, cancellationToken).ConfigureAwait(false);
                var (prompt, sourceBatch, maxTokens, fitted) = await prompts.PrepareAsync(source, new ConceptPromptInput(profile, past, brief.ExtraPrompt, sizes[index],
                    request.Focus, brief.Topics(topicsDone, sizes[index]), brief.Grounded ? DocumentGrounding.Empty : null, guide, null, types, channel),
                    brief, request.Model.Model, topicsDone,
                    outputPerConcept * outputBand.High, false, sent, cancellationToken).ConfigureAwait(false);
                if (fitted < sizes[index])
                {
                    // Only this many concepts leave room for the source's material: the rest of the run goes in batches of this size.
                    logger.LogInformation("Concept run {Run}: batch {Batch} holds {Fitted} concepts instead of {Size} so the passages fit the context", run.Id,
                        index + 1, fitted, sizes[index]);
                    sizes = [.. sizes.Take(index), .. ConceptRunPlanner.Batches(sizes.Skip(index).Sum(), fitted)];
                }

                var slice = sourceBatch.Topics;
                if (sourceBatch.Grounding is { } grounding)
                {
                    logger.LogInformation("Concept run {Run}: batch {Batch} is grounded in {Passages} passages of {Documents} documents", run.Id, index + 1,
                        grounding.Passages.Count, grounding.Documents.Count);
                    sent.UnionWith(grounding.Passages.Select(p => p.ChunkId).Where(id => id != Guid.Empty));
                }

                logger.LogInformation("Concept run {Run}: batch {Batch}/{Batches} of {Size} concepts with {Topics} topics, max_tokens {MaxTokens}, effort {Effort}, {Seconds} s {Language}",
                    run.Id, index + 1, sizes.Count, sizes[index], slice?.Count ?? 0, maxTokens, request.Model.Effort.Length > 0 ? request.Model.Effort : "automatic",
                    written.Seconds, profile.ContentLanguage);
                var (parsed, cut) = await call.AskAsync(client, request, run, prompt, maxTokens, label,
                    new ConceptCallPlace(index + 1, sizes.Count, sizes[index]), live, count => problems += count, cancellationToken).ConfigureAwait(false);
                var checkedConcepts = await repair.RepairAsync(client, request, run, prompt, [.. parsed.Concepts.Take(sizes[index])],
                    sourceBatch.Grounding, maxTokens, label, cancellationToken).ConfigureAwait(false);
                var slots = sourceBatch.Slots;
                var batchCandidates = checkedConcepts
                    .Select((c, i) => (Parsed: c, Subject: new DuplicateSubject(Guid.NewGuid(), 0, c.Title, c.Summary),
                        Slot: slots is not null && i < slots.Count ? slots[i] : null,
                        // The topic it was written for: the slot's, or (a documents run of found topics, no slots) the slice's i-th topic.
                        Topic: slots is not null && i < slots.Count ? slots[i].Topic : slice is not null && i < slice.Count ? slice[i] : string.Empty)).ToList();

                // Release 3: close to a retryable concept of an earlier run (written, no video) or to a sibling of the same topic = similar,
                // never thrown away. A concept this run already wrote is no earlier attempt: a repeat of it is still a duplicate.
                var topicOf = batchCandidates.Where(c => c.Slot is not null)
                    .ToDictionary(c => c.Subject.Id, c => Text.TurkishFold.Fold(c.Slot!.Topic));
                foreach (var earlier in accepted.Where(c => c.Topic.Length > 0))
                {
                    // A sibling written in an earlier batch of this run (a topic's concepts may straddle two batches).
                    topicOf[earlier.Id] = Text.TurkishFold.Fold(earlier.Topic);
                }

                var thisRun = accepted.Select(c => c.Id).ToHashSet();
                bool Soft(Guid candidate, Guid other) => (topics.Soft(other) && !thisRun.Contains(other))
                    || (topicOf.TryGetValue(candidate, out var mine) && topicOf.TryGetValue(other, out var theirs) && mine == theirs);
                var sifted = await sift.SiftAsync(request, run, [.. batchCandidates.Select(c => c.Subject)], subjects, Soft, cancellationToken)
                    .ConfigureAwait(false);
                var verdicts = sifted.Verdicts;
                semanticSkipped += sifted.Skipped ? 1 : 0;
                var batch = new List<Concept>();
                foreach (var (candidate, verdict) in batchCandidates.Zip(verdicts))
                {
                    if (!verdict.Result.Accepted)
                    {
                        rejected++;
                        logger.LogInformation("Concept run {Run}: a duplicate of #{Number} was thrown away", run.Id, verdict.Result.OtherNumber);
                        continue;
                    }

                    if (format.Check(candidate.Parsed.Content, profile.ContentLanguage, written.Seconds).Count > 0)
                    {
                        scenesMissing++;
                    }

                    var cited = sourceBatch.Grounding is { } used ? used.Titles(candidate.Parsed.Sources) : [];
                    if (sourceBatch.Grounding is not null && cited.Count == 0)
                    {
                        logger.LogWarning("Concept run {Run}: a concept named none of the documents it was given", run.Id);
                    }

                    batch.Add(new Concept
                    {
                        Id = candidate.Subject.Id,
                        ProfileId = profile.Id,
                        Title = candidate.Parsed.Title,
                        Summary = candidate.Parsed.Summary,
                        Content = candidate.Parsed.Content,
                        Language = profile.ContentLanguage,
                        Format = written.Format,
                        TargetSeconds = written.Seconds,
                        RunId = run.Id,
                        SimilarToId = verdict.Result.Kind == DuplicateKind.Similar ? verdict.Result.OtherId : null,
                        Similarity = verdict.Result.Kind == DuplicateKind.Similar ? verdict.Result.Similarity : null,
                        DuplicateNote = verdict.Result.Code,
                        Sources = string.Join("; ", cited),
                        PromptVersion = prompt.Version,
                        Topic = candidate.Topic,
                        ConceptType = TypeOf(types, candidate.Parsed, run.Id),
                        CreatedAtUtc = clock.GetUtcNow(),
                    });
                }

                await concepts.AddAsync(batch, CancellationToken.None).ConfigureAwait(false);
                var saved = sifted.Vectors.Where(e => batch.Any(b => b.Id == e.ConceptId)).ToList();
                if (saved.Count > 0)
                {
                    await embeddings.SaveAsync(saved, CancellationToken.None).ConfigureAwait(false);
                }

                accepted.AddRange(batch);
                run.Accepted = accepted.Count;
                run.RejectedDuplicates = rejected;
                await runs.UpdateAsync(run, CancellationToken.None).ConfigureAwait(false);
                topicsDone += sizes[index];
                // A topic counts as made once its last concept is written (release 3: a topic of three concepts split over two batches is
                // not done after the first).
                // Every slot that got a concept is told too, so a cut run leaves a half-done topic with only its missing siblings to write.
                progress?.Report(new ConceptBatch(index + 1, sizes.Count, batch, rejected, run.ActualUsd,
                    slots is not null
                        ? [.. slots.Take(batchCandidates.Count).Where(s => s.Last).Select(s => s.Topic)]
                        : slice?.Take(batchCandidates.Count).ToList())
                {
                    SlotsMade = slots is not null ? [.. slots.Take(batchCandidates.Count)] : [],
                });
                if (cut is not null)
                {
                    throw cut;
                }
            }

            run.Status = RunStatus.Succeeded;
            logger.LogInformation("Concept run {Run} finished: {Accepted} kept, {Rejected} duplicates thrown away, {Problems} unreadable, {Usd} USD, {Seconds:0} s",
                run.Id, accepted.Count, rejected, problems, run.ActualUsd, (clock.GetUtcNow() - run.StartedAtUtc).TotalSeconds);
        }
        catch (OperationCanceledException)
        {
            run.Status = RunStatus.Canceled;
            errorCode = "canceled";
            logger.LogInformation("Concept run {Run} canceled after {Count} concepts", run.Id, accepted.Count);
        }
        catch (ProviderException ex)
        {
            run.Status = RunStatus.Failed;
            run.Error = ex.Code;
            errorCode = ex.Code;
            errorDetail = ex.Message;
            logger.LogError("Concept run {Run} failed ({Code}, request {RequestId}): {Message}", run.Id, ex.Code, ex.RequestId.Length > 0 ? ex.RequestId : "-",
                ex.Message);
        }
        finally
        {
            run.FinishedAtUtc = clock.GetUtcNow();
            run.Accepted = accepted.Count;
            run.RejectedDuplicates = rejected;
            await runs.UpdateAsync(run, CancellationToken.None).ConfigureAwait(false);
        }

        return new ConceptRunResult(run, accepted, rejected, problems, errorCode, errorDetail, semanticSkipped)
        {
            ScenesMissing = scenesMissing,
        };
    }

    /// <summary>
    /// The type kept with a concept: the brief's chosen type, otherwise the one the model answered when it is a known type (an unknown answer is
    /// logged and kept as none).
    /// </summary>
    private string TypeOf(ConceptTypeGuide types, ParsedConcept concept, Guid run)
    {
        if (types.ChosenId.Length > 0)
        {
            return types.ChosenId;
        }

        if (conceptTypes.Find(concept.ConceptType) is { } type)
        {
            return type.Id;
        }

        if (concept.ConceptType.Length > 0)
        {
            logger.LogWarning("Concept run {Run}: the model answered an unknown concept type; the concept keeps none", run);
        }

        return string.Empty;
    }
}
