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
/// Generate: batches as large as fit the batch's max_tokens at the high end of that output (<see cref="BatchSizeAsync"/>, 20 at most; 0.1.7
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
/// repair request together, with their concrete findings (<see cref="ConceptPromptBuilder.BuildRepair"/>, paid and counted like the batch;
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
public sealed class ConceptGenerator(IConceptStore concepts, IRunStore runs, IChatClientFactory chats, ICostCalculator costs,
    IPromptMemorySource memory, IEmbeddingStore embeddings, IEmbeddingService embedder, IEnumerable<IConceptSource> sources, TimeProvider clock,
    Scenes.ISceneFormat format, IPromptGuidance guidance, ITopicHistorySource topicHistory, IConceptTypeCatalog conceptTypes, IInterestReader interest,
    IJsonAnswerRetry retry, Duplicates.ISemanticCheck semanticCheck, Duplicates.IDuplicateCheck duplicateCheck,
    IConceptOutputBudget outputBudget, IConceptResponseParser responseParser, Profiles.IContentLanguageProvider languages, ILogger<ConceptGenerator> logger) : IConceptGenerator
{
    private readonly List<ConceptEmbedding> _pendingEmbeddings = [];
    private readonly IReadOnlyList<IConceptSource> _sources = [.. sources];

    /// <summary>
    /// The source that handles <paramref name="brief"/> (0.1.21: "Konu öner", "Fikirden", "Belgelerden"; the page's choice is the brief, the
    /// generator only asks which registered source takes it). None is a programming error.
    /// </summary>
    public IConceptSource SourceOf(ConceptBrief brief)
    {
        ArgumentNullException.ThrowIfNull(brief);
        return _sources.FirstOrDefault(s => s.Handles(brief)) ?? throw new InvalidOperationException($"No concept source takes a {brief.GetType().Name}.");
    }

    /// <summary>Band around a measured per-concept output (it already contains the thinking tokens).</summary>
    public static readonly (double Low, double High) MeasuredBand = (0.85, 1.15);

    /// <summary>
    /// The estimate of a run of <paramref name="brief"/> (<paramref name="focus"/>: the chosen focus line, empty = none;
    /// <paramref name="effort"/>: the chosen effort, empty = automatic): every batch's prompt as <see cref="GenerateAsync"/> sends it.
    /// </summary>
    public async Task<CostEstimate> EstimateAsync(Profile profile, ConceptBrief brief, string focus, Models.CatalogModel model, string effort,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(brief);
        ArgumentNullException.ThrowIfNull(model);
        var count = brief.Count;
        var source = SourceOf(brief);
        var past = await memory.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
        var (perConcept, band) = await OutputPerConceptAsync(profile, model, effort, cancellationToken).ConfigureAwait(false);
        var roof = outputBudget.MaxOutputTokens(model);
        var total = CostEstimate.Zero;
        var first = true;
        var offset = 0;
        var high = perConcept * band.High;
        var guide = Guide(profile, model);
        var types = Types(profile, brief);
        var channel = await interest.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
        var planned = source.BatchSize(brief, model, Math.Min(outputBudget.BatchSize(roof, high), guide.MaxConceptsPerCall), high);
        while (offset < count)
        {
            var asked = Math.Min(planned, count - offset);
            var (prompt, batch, batchRoof, size) = await BatchPromptAsync(source, new ConceptPromptInput(profile, past, brief.ExtraPrompt, asked, focus,
                brief.Topics(offset, asked), brief.Grounded ? DocumentGrounding.Empty : null, guide, null, types, channel), brief, model, offset, high, true, null,
                cancellationToken)
                .ConfigureAwait(false);
            planned = Math.Min(planned, size);
            offset += size;
            var system = costs.Tokens(prompt.System, profile.ContentLanguage);
            var user = costs.Tokens(prompt.User, profile.ContentLanguage) + batch.EstimatedTokens;
            var output = size * perConcept;
            total = total.Plus(costs.EstimateChat(model, system + user, first ? 0 : system, (long)Math.Min(output * band.Low, batchRoof),
                (long)Math.Min(output * band.High, batchRoof)));
            first = false;
        }

        return total;
    }

    /// <summary>
    /// The estimate of the semantic duplicate check: title and summary of every new concept are embedded once (about
    /// <see cref="EmbeddingTokensPerConcept"/> tokens each), and so are the profile's earlier concepts that have no vector of this model yet
    /// (the backfill: up to <see cref="BackfillLimit"/> per batch of 20; 0.1.6 left them out of the estimate). A local model costs nothing,
    /// but the backfill count is still returned: embedding hundreds of earlier concepts takes a while on this computer.
    /// </summary>
    public async Task<(CostEstimate Estimate, int Backfill)> EstimateEmbeddingAsync(Profile profile, Models.CatalogModel model, int count,
        CancellationToken cancellationToken, int batchSize = ConceptLimits.BatchSize)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(model);
        count = Math.Clamp(count, ConceptLimits.CountMin, ConceptLimits.CountMax);
        var history = await concepts.HistoryAsync(profile.Id, cancellationToken).ConfigureAwait(false);
        var embedded = (await embeddings.ListAsync(profile.Id, model.Id, cancellationToken).ConfigureAwait(false)).Select(e => e.ConceptId).ToHashSet();
        var missing = history.Count(h => !embedded.Contains(h.Id));
        var backfill = Math.Min(missing, BackfillLimit * Batches(count, batchSize).Count());
        if (model.Origin == ModelOrigin.Local)
        {
            return (CostEstimate.Zero, backfill);
        }

        var tokens = (count + backfill) * (long)Math.Ceiling(EmbeddingTokensPerConcept * languages.Of(profile.ContentLanguage).EmbeddingTokenFactor);
        var usd = tokens * model.InputUsd / 1_000_000m;
        return (new CostEstimate(usd, usd, tokens, 0, 0), backfill);
    }

    /// <summary>
    /// Concepts per batch for <paramref name="model"/> at <paramref name="effort"/>: as many as fit the batch's max_tokens at the high end of
    /// the expected output per concept (thinking included), so a full batch is not cut off by its own roof (20 at most).
    /// </summary>
    public async Task<int> BatchSizeAsync(Profile profile, Models.CatalogModel model, string effort, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(model);
        var (perConcept, band) = await OutputPerConceptAsync(profile, model, effort, cancellationToken).ConfigureAwait(false);
        return Math.Min(outputBudget.BatchSize(outputBudget.MaxOutputTokens(model), perConcept * band.High), Guide(profile, model).MaxConceptsPerCall);
    }

    /// <summary>The content kind's lines and the prompt mode of the concept prompts of <paramref name="model"/> (0.1.72).</summary>
    private PromptGuide Guide(Profile profile, Models.CatalogModel model) =>
        guidance.For(profile, model, ContentKinds.PromptPart.Concept, languages.PromptLanguage(profile.ContentLanguage));

    /// <summary>The concept types of a run's prompts in the profile's prompt language, with the brief's chosen type (release 3).</summary>
    private ConceptTypeGuide Types(Profile profile, ConceptBrief brief) =>
        conceptTypes.Guide(brief.ConceptType, languages.PromptLanguage(profile.ContentLanguage));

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

    /// <summary>Concepts per batch of <paramref name="brief"/>: what the answer limit allows, lowered by the brief's source when it needs to.</summary>
    public async Task<int> BatchSizeAsync(Profile profile, ConceptBrief brief, Models.CatalogModel model, string effort, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(brief);
        ArgumentNullException.ThrowIfNull(model);
        var fitting = await BatchSizeAsync(profile, model, effort, cancellationToken).ConfigureAwait(false);
        var (perConcept, band) = await OutputPerConceptAsync(profile, model, effort, cancellationToken).ConfigureAwait(false);
        return SourceOf(brief).BatchSize(brief, model, fitting, perConcept * band.High);
    }

    /// <summary>Tokens of one concept's title and summary in English (other languages: <see cref="Profiles.OutputLanguage.EmbeddingTokenFactor"/>; Turkish about twice).</summary>
    public const int EmbeddingTokensPerConcept = 80;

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
        var source = SourceOf(brief);
        var estimate = await EstimateAsync(profile, brief, request.Focus, request.Model.Model, request.Model.Effort, cancellationToken)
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
        var sizes = Batches(count, await BatchSizeAsync(profile, brief, request.Model.Model, request.Model.Effort, cancellationToken).ConfigureAwait(false)).ToList();
        var (outputPerConcept, outputBand) = await OutputPerConceptAsync(profile, request.Model.Model, request.Model.Effort, cancellationToken).ConfigureAwait(false);
        var errorCode = string.Empty;
        var errorDetail = string.Empty;
        var semanticSkipped = 0;
        var scenesMissing = 0;
        var label = responseParser.SceneLabel(profile.ContentLanguage);
        var guide = Guide(profile, request.Model.Model);
        var types = Types(profile, brief);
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
                var subjects = await concepts.HistoryAsync(profile.Id, cancellationToken).ConfigureAwait(false);
                var past = await memory.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
                var topics = await topicHistory.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
                var (prompt, sourceBatch, maxTokens, fitted) = await BatchPromptAsync(source, new ConceptPromptInput(profile, past, brief.ExtraPrompt, sizes[index],
                    request.Focus, brief.Topics(topicsDone, sizes[index]), brief.Grounded ? DocumentGrounding.Empty : null, guide, null, types, channel),
                    brief, request.Model.Model, topicsDone,
                    outputPerConcept * outputBand.High, false, sent, cancellationToken).ConfigureAwait(false);
                if (fitted < sizes[index])
                {
                    // Only this many concepts leave room for the source's material: the rest of the run goes in batches of this size.
                    logger.LogInformation("Concept run {Run}: batch {Batch} holds {Fitted} concepts instead of {Size} so the passages fit the context", run.Id,
                        index + 1, fitted, sizes[index]);
                    sizes = [.. sizes.Take(index), .. Batches(sizes.Skip(index).Sum(), fitted)];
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
                    profile.TargetSeconds, profile.ContentLanguage);
                ProviderException? cut = null;
                var batchNumber = index + 1;
                var batchSize = sizes[index];
                IProgress<ChatProgress>? call = live is null
                    ? null
                    : new ForwardProgress<ChatProgress>(p => live.Report(new ConceptCallProgress(batchNumber, sizes.Count, batchSize, p,
                        Math.Min(batchSize, responseParser.CompleteCount(p.Text)))));

                // An answer without one readable concept is asked again (the same request, at most twice; JsonAnswerRetry). Every attempt is
                // charged to the run. A cut-off answer is not asked again: its complete concepts are kept and the run ends after this batch.
                var parsed = await retry.RunAsync($"Concept run {run.Id}: batch {batchNumber}", async (_, token) =>
                {
                    string answer;
                    cut = null;
                    try
                    {
                        var response = await client.SendAsync(new ChatRequest(prompt.System, prompt.User, CacheSystem: true, Schema: prompt.Schema,
                            MaxOutputTokens: maxTokens,
                            Effort: request.Model.Effort, Stream: true, Progress: call), token).ConfigureAwait(false);
                        Charge(run, request, response.Usage, response.ReportedCostUsd);
                        answer = response.Text;
                    }
                    catch (ProviderException ex) when (ex.ChargedUsage is { } charged)
                    {
                        Charge(run, request, charged, null);
                        if (!ex.IsTruncated || ex.PartialText.Length == 0)
                        {
                            throw;
                        }

                        // The cut-off answer was paid for: keep the complete concepts before the cut, then stop the run.
                        logger.LogWarning("Concept run {Run}: batch {Batch} was cut off ({Code}, stop reason {StopReason}, max_tokens {MaxTokens}, {Output} output tokens); keeping the complete concepts before the cut",
                            run.Id, batchNumber, ex.Code, ex.StopReason.Length > 0 ? ex.StopReason : "-", maxTokens, charged.Output);
                        cut = ex;
                        answer = ex.PartialText;
                    }
                    catch (OperationCanceledException)
                    {
                        ChargeCanceled(run, request, prompt.System, prompt.User);
                        throw;
                    }

                    var read = responseParser.Parse(answer, label);
                    problems += read.Problems.Count;
                    foreach (var problem in read.Problems)
                    {
                        logger.LogWarning("Concept run {Run}: {Problem}", run.Id, problem);
                    }

                    if (read.Concepts.Count == 0 && cut is not null)
                    {
                        throw cut;
                    }

                    return new JsonAttempt<ConceptParseResult>(read.Concepts.Count > 0 ? read : null, answer);
                }, logger, cancellationToken).ConfigureAwait(false);
                var checkedConcepts = await RepairScenesAsync(client, request, run, prompt, [.. parsed.Concepts.Take(sizes[index])],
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
                var verdicts = request.LocalCheck
                    ? duplicateCheck.Sift(batchCandidates.Select(c => c.Subject), subjects, profile.ContentLanguage, Soft)
                    : batchCandidates.Select(c => new DuplicateVerdict(c.Subject, DuplicateResult.None)).ToList();
                var semantic = await SemanticAsync(request, run, verdicts, subjects, Soft, cancellationToken).ConfigureAwait(false);
                verdicts = semantic.Verdicts;
                semanticSkipped += semantic.Skipped ? 1 : 0;
                var batch = new List<Concept>();
                foreach (var (candidate, verdict) in batchCandidates.Zip(verdicts))
                {
                    if (!verdict.Result.Accepted)
                    {
                        rejected++;
                        logger.LogInformation("Concept run {Run}: a duplicate of #{Number} was thrown away", run.Id, verdict.Result.OtherNumber);
                        continue;
                    }

                    if (format.Check(candidate.Parsed.Content, profile.ContentLanguage, profile.TargetSeconds).Count > 0)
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
                var saved = _pendingEmbeddings.Where(e => batch.Any(b => b.Id == e.ConceptId)).ToList();
                _pendingEmbeddings.Clear();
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
    /// The scene check of a batch's concepts (<see cref="Scenes.ISceneFormat.Check"/>) and its one repair: the concepts that fail are sent back together
    /// with their findings (the batch's own system part, so the cache is read; a documents run gets its documents and passages again,
    /// <paramref name="grounding"/>), streamed like the batch so a slow model is not cut by a single time limit. The answers are matched to
    /// the concepts by title (<see cref="ConceptRepairMatch"/>, never by position alone), and a repaired concept replaces its original when it
    /// has fewer findings (its document numbers kept when it names none). A cut-off answer still gives its complete concepts; a failed call
    /// keeps the originals; what either charged is counted, and a cancel counts the prompt as an estimate like the batch.
    /// Returns the concepts in their order.
    /// </summary>
    private async Task<IReadOnlyList<ParsedConcept>> RepairScenesAsync(IChatClient client, ConceptRequest request, Run run,
        ConceptPrompt prompt, List<ParsedConcept> concepts, DocumentGrounding? grounding, int maxTokens, string label, CancellationToken cancellationToken)
    {
        var profile = request.Profile;
        IReadOnlyList<SceneProblem> Check(ParsedConcept concept) => format.Check(concept.Content, profile.ContentLanguage, profile.TargetSeconds);
        var failing = concepts.Select((c, i) => (Index: i, Problems: Check(c))).Where(f => f.Problems.Count > 0).ToList();
        if (failing.Count == 0)
        {
            return concepts;
        }

        // Only the numbers and the findings are logged: the titles come from the model.
        logger.LogWarning("Concept run {Run}: {Count} of {Total} concepts failed the scene check ({Problems}); asking for one repair", run.Id, failing.Count,
            concepts.Count, string.Join(" | ", failing.Select(f => (f.Index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ": "
                + string.Join("; ", f.Problems))));
        var user = ConceptPromptBuilder.BuildRepair(profile, [.. failing.Select(f => new ConceptRepairItem(concepts[f.Index], f.Problems))], grounding,
            Guide(profile, request.Model.Model).Length);
        string? answer = null;
        try
        {
            var response = await client.SendAsync(new ChatRequest(prompt.System, user, CacheSystem: true, Schema: prompt.Schema, MaxOutputTokens: maxTokens,
                Effort: request.Model.Effort, Stream: true), cancellationToken).ConfigureAwait(false);
            Charge(run, request, response.Usage, response.ReportedCostUsd);
            answer = response.Text;
        }
        catch (ProviderException ex)
        {
            if (ex.ChargedUsage is { } charged)
            {
                Charge(run, request, charged, null);
            }

            if (ex.IsTruncated && ex.PartialText.Length > 0)
            {
                logger.LogWarning("Concept run {Run}: the scene repair was cut off ({Code}); its complete concepts are used", run.Id, ex.Code);
                answer = ex.PartialText;
            }
            else
            {
                logger.LogWarning("Concept run {Run}: the scene repair failed ({Code}); the concepts are kept as they are", run.Id, ex.Code);
            }
        }
        catch (OperationCanceledException)
        {
            ChargeCanceled(run, request, prompt.System, user);
            throw;
        }

        if (answer is not null)
        {
            var sent = failing.Select(f => concepts[f.Index]).ToList();
            var pairs = ConceptRepairMatch.Match(sent, responseParser.Parse(answer, label).Concepts);
            var unmatched = 0;
            for (var i = 0; i < failing.Count; i++)
            {
                if (pairs[i] is not { } fixedConcept)
                {
                    unmatched++;
                    continue;
                }

                if (Check(fixedConcept).Count < failing[i].Problems.Count)
                {
                    var kept = fixedConcept.Sources.Count > 0 ? fixedConcept : fixedConcept with { Sources = sent[i].Sources };
                    concepts[failing[i].Index] = kept.ConceptType.Length > 0 ? kept : kept with { ConceptType = sent[i].ConceptType };
                }
            }

            if (unmatched > 0)
            {
                logger.LogWarning("Concept run {Run}: {Unmatched} concepts got no matching answer in the scene repair; they are kept as they were", run.Id,
                    unmatched);
            }
        }

        var missing = concepts.Count(c => Check(c).Count > 0);
        if (missing > 0)
        {
            logger.LogWarning("Concept run {Run}: {Missing} concepts still fail the scene check after the repair; they are kept with a warning", run.Id, missing);
        }
        else
        {
            logger.LogInformation("Concept run {Run}: the scene repair fixed every concept", run.Id);
        }

        return concepts;
    }

    /// <summary>
    /// A call canceled while it ran: the provider may bill the prompt (and what was written so far, which is not known here), so at least the
    /// prompt is counted, as an estimate, and the month's spending does not miss the call.
    /// </summary>
    private void ChargeCanceled(Run run, ConceptRequest request, string system, string user)
    {
        var input = costs.Tokens(system, request.Profile.ContentLanguage) + costs.Tokens(user, request.Profile.ContentLanguage);
        run.InputTokens += input;
        run.ActualUsd += costs.Exact(request.Model.Model, new ChatUsage(input, 0, 0, 0));
        run.CostExact = false;
    }

    /// <summary>
    /// One batch's prompt: <paramref name="input"/> as the brief alone would send it is measured, the brief's source fills the batch (its
    /// extra request, topics and, for documents, the passages that fit next to that prompt and the batch's output), and the prompt is built
    /// again with what the source gave. Returns the prompt, the source's batch, the batch's answer limit and its size (smaller than asked when
    /// the source could fit only that many next to its material; <paramref name="used"/>: what earlier batches of the run sent).
    /// </summary>
    private async Task<(ConceptPrompt Prompt, ConceptSourceBatch Batch, int MaxOutput, int Size)> BatchPromptAsync(IConceptSource source, ConceptPromptInput input,
        ConceptBrief brief, Models.CatalogModel model, int offset, double perConceptHigh, bool estimate, IReadOnlySet<Guid>? used,
        CancellationToken cancellationToken)
    {
        var bare = ConceptPromptBuilder.Build(input);
        var language = input.Profile.ContentLanguage;
        var roof = outputBudget.MaxOutputTokens(model);
        var request = new ConceptSourceRequest(input.Profile, brief, model, offset, input.Count, costs.Tokens(bare.System, language) + costs.Tokens(bare.User, language),
            (long)Math.Ceiling(input.Count * perConceptHigh), roof, estimate, used);
        var batch = await source.PrepareAsync(request, cancellationToken).ConfigureAwait(false);
        var size = batch.Size is { } fitted ? Math.Clamp(fitted, 1, input.Count) : input.Count;
        var prompt = ConceptPromptBuilder.Build(input with
        {
            Count = size,
            ExtraPrompt = batch.ExtraPrompt,
            Topics = batch.Topics,
            Slots = batch.Slots,
            Grounding = batch.Grounding ?? input.Grounding,
        });
        return (prompt, batch, batch.MaxOutputTokens is { } lower ? Math.Min(lower, roof) : roof, size);
    }

    /// <summary>Batch sizes of a count at the largest batch (20, 20, …, rest).</summary>
    public static IEnumerable<int> Batches(int count) => Batches(count, ConceptLimits.BatchSize);

    /// <summary>Batch sizes of a count with <paramref name="size"/> per batch (size, size, …, rest; the size is kept within 1–20).</summary>
    public static IEnumerable<int> Batches(int count, int size)
    {
        size = Math.Clamp(size, 1, ConceptLimits.BatchSize);
        for (var left = count; left > 0; left -= size)
        {
            yield return Math.Min(left, size);
        }
    }

    /// <summary>
    /// The expected output of one concept and its band: the profile's measured average ± 15 % (it already holds the thinking), or before the
    /// first run the size expected from the target length × the thinking share of <paramref name="effort"/>.
    /// </summary>
    private async Task<(double PerConcept, (double Low, double High) Band)> OutputPerConceptAsync(Profile profile, Models.CatalogModel model, string effort,
        CancellationToken cancellationToken)
    {
        var average = await runs.AverageConceptOutputTokensAsync(profile.Id, cancellationToken).ConfigureAwait(false);
        return average > 0
            ? (average, MeasuredBand)
            : (outputBudget.TokensPerConcept(profile.ContentLanguage, profile.TargetSeconds), outputBudget.ThinkingShare(model, effort ?? string.Empty));
    }

    /// <summary>
    /// Layer 3 (optional): embeds the candidates that passed the local check, compares them with the stored vectors of the profile and
    /// with each other, drops duplicates, marks similar ones and stores the new vectors. A failure only skips this layer for the batch: it is
    /// logged with its cause and reported back (<c>Skipped</c>) so the page can tell the user.
    /// </summary>
    private async Task<(IReadOnlyList<DuplicateVerdict> Verdicts, bool Skipped)> SemanticAsync(ConceptRequest request, Run run, IReadOnlyList<DuplicateVerdict> verdicts,
        IReadOnlyList<DuplicateSubject> history, Func<Guid, Guid, bool> soft, CancellationToken cancellationToken)
    {
        if (request.Embedding is not { } model || verdicts.All(v => !v.Result.Accepted))
        {
            return (verdicts, false);
        }

        try
        {
            var stored = await embeddings.ListAsync(request.Profile.Id, model.Model.Id, cancellationToken).ConfigureAwait(false);
            var byId = history.ToDictionary(h => h.Id);
            var pool = stored.Where(e => byId.ContainsKey(e.ConceptId)).Select(e => (Subject: byId[e.ConceptId], Vector: semanticCheck.FromBytes(e.Vector))).ToList();
            await BackfillAsync(request, run, model, history, pool, cancellationToken).ConfigureAwait(false);
            var candidates = verdicts.Where(v => v.Result.Accepted).ToList();
            var result = await embedder.EmbedAsync(model, candidates.Select(v => semanticCheck.Text(v.Subject.Title, v.Subject.Summary)).ToList(), cancellationToken)
                .ConfigureAwait(false);
            run.ActualUsd += result.Tokens * model.Model.InputUsd / 1_000_000m;
            var output = new List<DuplicateVerdict>();
            var keep = new List<ConceptEmbedding>();
            var index = 0;
            foreach (var verdict in verdicts)
            {
                if (!verdict.Result.Accepted)
                {
                    output.Add(verdict);
                    continue;
                }

                var vector = result.Vectors[index++];
                // The hard and the soft earlier concepts are weighed apart: a duplicate of a made video is never hidden behind a retryable one.
                var semantic = semanticCheck.Check(vector, pool, other => soft(verdict.Subject.Id, other));

                var chosen = semantic.Kind == DuplicateKind.Duplicate || (semantic.Kind == DuplicateKind.Similar && verdict.Result.Kind == DuplicateKind.New)
                    ? semantic : verdict.Result;
                output.Add(verdict with { Result = chosen });
                if (chosen.Accepted)
                {
                    pool.Add((verdict.Subject, vector));
                    keep.Add(new ConceptEmbedding
                    {
                        ConceptId = verdict.Subject.Id,
                        ProfileId = request.Profile.Id,
                        Model = model.Model.Id,
                        Dimensions = vector.Length,
                        Vector = semanticCheck.ToBytes(vector),
                    });
                }
            }

            _pendingEmbeddings.AddRange(keep);
            return (output, false);
        }
        catch (Exception ex) when (ex is ProviderException or InvalidOperationException or ArgumentException)
        {
            logger.LogWarning(ex, "Semantic duplicate check skipped for this batch ({Provider}/{Model})", model.Model.Provider, model.Model.Id);
            return (verdicts, true);
        }
    }

    /// <summary>
    /// The earlier concepts of the profile that have no vector of this model yet (made before the meaning check was turned on, or with
    /// another model) are embedded now, the newest <see cref="BackfillLimit"/> per batch (each batch reads the stored vectors again, so the
    /// next batch goes on with the older ones), and stored; so the check compares with them too.
    /// </summary>
    private async Task BackfillAsync(ConceptRequest request, Run run, Models.ResolvedModel model, IReadOnlyList<DuplicateSubject> history,
        List<(DuplicateSubject Subject, float[] Vector)> pool, CancellationToken cancellationToken)
    {
        var known = pool.Select(p => p.Subject.Id).ToHashSet();
        var missing = history.Where(h => !known.Contains(h.Id)).OrderByDescending(h => h.Number).Take(BackfillLimit).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        var result = await embedder.EmbedAsync(model, missing.Select(h => semanticCheck.Text(h.Title, h.Summary)).ToList(), cancellationToken).ConfigureAwait(false);
        run.ActualUsd += result.Tokens * model.Model.InputUsd / 1_000_000m;
        var rows = new List<ConceptEmbedding>();
        for (var i = 0; i < missing.Count; i++)
        {
            pool.Add((missing[i], result.Vectors[i]));
            rows.Add(new ConceptEmbedding
            {
                ConceptId = missing[i].Id,
                ProfileId = request.Profile.Id,
                Model = model.Model.Id,
                Dimensions = result.Vectors[i].Length,
                Vector = semanticCheck.ToBytes(result.Vectors[i]),
            });
        }

        await embeddings.SaveAsync(rows, CancellationToken.None).ConfigureAwait(false);
        logger.LogInformation("Meaning check: {Count} earlier concepts without a vector of {Model} were embedded ({Tokens} tokens)", rows.Count,
            model.Model.Id, result.Tokens);
    }

    /// <summary>Earlier concepts embedded per batch at most when the meaning check is turned on or its model changes.</summary>
    public const int BackfillLimit = 300;

    private void Charge(Run run, ConceptRequest request, ChatUsage usage, decimal? reported)
    {
        run.InputTokens += usage.Input;
        run.CachedTokens += usage.CacheRead;
        run.CacheWriteTokens += usage.CacheWrite;
        run.OutputTokens += usage.Output;
        run.ActualUsd += costs.Exact(request.Model.Model, usage, reported);
    }
}
