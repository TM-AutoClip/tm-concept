using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Interest;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;
using TMConcept.Core.Settings;
using TMConcept.Core.Text;

namespace TMConcept.Core.Concepts;

/// <summary>
/// "Suggest topics" on the concept page: ONE call (no batching, also for 100 topics) to the cheap chat model of the profile's topics step
/// with the prompt of <see cref="ConceptPromptBuilder.BuildTopics"/> (Prompts/&lt;lang&gt;/topics.txt: the channel content and format, the
/// chosen fine-tuning, the profile's covered concepts, topic dislikes and rated videos from <see cref="IPromptMemorySource"/>, the newest
/// <see cref="PromptMemoryLimits.ShownSent"/> topics it suggested before that were not picked: "recently shown, not chosen this time; may come
/// again if they still fit, but most should be new"); the answer is the asked number
/// (<see cref="TopicLimits"/>, 5-100) of short topics in the interface language (the user reads and ticks them on the page; each ticked
/// topic later becomes exactly one concept). The kept suggestions are the profile's memory of what was suggested and which were picked: the tick
/// list itself lives on the page (0.1.13 removed the 0.1.12 stored "selected" list). The extra request is not sent (0.1.12): the old prompt told the model to
/// follow it even outside the channel's scope, and topics drifted away from the channel. The call is a run of its own (<see cref="RunKind.Topics"/>), so the month's spending counts it, also
/// when it fails after being billed. It is meant to be cheap and quick: effort low (none for a model without effort levels; the user's
/// effort choice is not used), streamed, cancelable, with room for thinking (0.1.7 gave it 1 500 tokens and Haiku 5.5 at effort high was
/// cut before writing a topic, 8 Nov 2026). A cut-off answer still gives the complete topics before the cut. A model may still repeat
/// itself: a topic equal (folded, see <see cref="TurkishFold"/>) to a picked suggestion or a concept title is dropped here and counted; one
/// that was only shown before is not (17 Nov 2026, the developer: picking 5 of 20 does not make the other 15 bad); the kept ones are saved as
/// the profile's suggestions.
/// Release 3 (report "concept-konu-istem-yatay" §1 and §3, the developer's decisions 1, 2 and 4 of 29 Nov 2026): what may not come again is
/// <see cref="ITopicHistorySource"/>'s alone: only a topic MADE INTO A VIDEO (and one trashed for its topic) is dropped here; a topic that was
/// only written as a concept is RETRYABLE: listed apart, it may come back with a new angle or another type. The prompt also carries the
/// channel's weighted interest (<see cref="IInterestReader"/>: themes with their share; they steer about 70 % of the topics, the rest explore).
/// </summary>
public sealed class TopicSuggester(ITopicSuggestionStore suggestions, IPromptMemorySource memory, IRunStore runs, IChatClientFactory chats, ICostCalculator costs, TimeProvider clock,
    ISettingsStore settings, PromptStyles.IPromptGuidance guidance, ITopicHistorySource topicHistory, IInterestReader interest, IJsonAnswerRetry retry,
    ILogger<TopicSuggester> logger)
{

    /// <summary>
    /// The default max_tokens of the call (thinking included), lowered to the model's limit when that is smaller. Only what is produced is
    /// paid for, so this is a roof, not what the call costs. Settings → General changes it (<see cref="AppSettings.TopicMaxOutputTokens"/>,
    /// within <see cref="TopicLimits.OutputMin"/>-<see cref="TopicLimits.OutputLimit"/>).
    /// </summary>
    public const int OutputMax = 16_000;

    /// <summary>A max_tokens setting kept within <see cref="TopicLimits.OutputMin"/>-<see cref="TopicLimits.OutputLimit"/> (0 or less = <see cref="OutputMax"/>).</summary>
    public static int ClampOutput(int value) => value <= 0 ? OutputMax : Math.Clamp(value, TopicLimits.OutputMin, TopicLimits.OutputLimit);

    /// <summary>Fewest output tokens of an answer of <paramref name="count"/> topics (about 12 tokens for a short English topic).</summary>
    public static int OutputMinFor(int count) => 12 * Clamp(count);

    /// <summary>
    /// Output tokens of a usual answer of <paramref name="count"/> topics at effort low (the high end of the estimate): about 1 000 of thinking
    /// and the scope line, then up to 50 per topic (a Turkish topic of 90 characters is 35-45 tokens). 10 topics = 1 500, 100 = 6 000: still
    /// well under <see cref="OutputMax"/>, so 100 topics stay one call. Lowered to <see cref="OutputFor"/> in the estimate.
    /// </summary>
    public static int OutputExpectedFor(int count) => 1_000 + (50 * Clamp(count));

    /// <summary>The asked number of topics kept within <see cref="TopicLimits"/>.</summary>
    public static int Clamp(int count) => Math.Clamp(count, TopicLimits.CountMin, TopicLimits.CountMax);

    /// <summary>The effort sent when the model has it (otherwise its lowest known level, see <see cref="EffortFor"/>).</summary>
    public const string Effort = "low";

    /// <summary>Effort levels from the cheapest up (a model's own list may hold only some of them).</summary>
    private static readonly string[] EffortOrder = ["minimal", "low", "medium", "high", "xhigh", "max"];

    /// <summary>
    /// The effort sent with <paramref name="model"/>: <see cref="Effort"/> when it has it, otherwise the lowest of its levels known to
    /// <see cref="EffortOrder"/> (a model with "minimal, medium, high" gets minimal, not the automatic high); none without effort levels.
    /// </summary>
    public static string EffortFor(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.Efforts.Contains(Effort))
        {
            return Effort;
        }

        return EffortOrder.FirstOrDefault(model.Efforts.Contains) ?? string.Empty;
    }

    /// <summary>
    /// max_tokens for <paramref name="model"/>: <paramref name="roof"/> (the setting; default <see cref="OutputMax"/>), or the model's limit when
    /// it is smaller.
    /// </summary>
    public static int OutputFor(CatalogModel model, int roof = OutputMax)
    {
        ArgumentNullException.ThrowIfNull(model);
        roof = ClampOutput(roof);
        return model.MaxOutputTokens > 0 ? Math.Min(roof, model.MaxOutputTokens) : roof;
    }

    /// <summary>The max_tokens setting (<see cref="AppSettings.TopicMaxOutputTokens"/>); the default when the settings cannot be read.</summary>
    public async Task<int> OutputMaxAsync(CancellationToken cancellationToken)
    {
        try
        {
            return ClampOutput((await settings.GetAsync(cancellationToken).ConfigureAwait(false)).TopicMaxOutputTokens);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            logger.LogWarning(ex, "The topic answer limit could not be read; {Default} is used", OutputMax);
            return OutputMax;
        }
    }

    /// <summary>The estimate of one press with <paramref name="model"/>.</summary>
    public async Task<CostEstimate> EstimateAsync(Profile profile, CatalogModel model, string focus, int count, string language,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        count = Clamp(count);
        var (system, user, _) = await PromptAsync(profile, model, focus, count, language, cancellationToken).ConfigureAwait(false);
        var roof = OutputFor(model, await OutputMaxAsync(cancellationToken).ConfigureAwait(false));
        return costs.EstimateChat(model, costs.Tokens(system + user, language), 0, Math.Min(OutputMinFor(count), roof), Math.Min(OutputExpectedFor(count), roof));
    }

    /// <summary>
    /// Asks for <paramref name="count"/> topics (kept within <see cref="TopicLimits"/>); <paramref name="progress"/> gets the call's steps
    /// (sent, thinking, writing, done). The topics come back already kept as the profile's suggestions, with their ids.
    /// </summary>
    public async Task<TopicSuggestions> SuggestAsync(Profile profile, ResolvedModel model, string focus, int count, string language,
        IProgress<ChatProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(model);
        count = Clamp(count);
        var (system, user, earlier) = await PromptAsync(profile, model.Model, focus, count, language, cancellationToken).ConfigureAwait(false);
        var started = clock.GetUtcNow();
        var run = new Run
        {
            ProfileId = profile.Id,
            Kind = RunKind.Topics,
            Provider = model.Model.Provider,
            Model = model.Model.Id,
            KeyLabel = model.Key.Label,
            Requested = count,
            StartedAtUtc = started,
        };
        var input = 0L;
        var output = 0L;
        decimal spent = 0;
        var cut = false;
        var text = string.Empty;
        IReadOnlyList<string> parsed;
        try
        {
            var effort = EffortFor(model.Model);
            var roof = await OutputMaxAsync(cancellationToken).ConfigureAwait(false);
            var client = chats.Create(model.Model, model.Key.Secret);

            // An answer without one readable topic is asked again, at most twice (JsonAnswerRetry); every attempt is paid and counted here.
            parsed = await retry.RunAsync<IReadOnlyList<string>>("Topic suggestions", async (_, token) =>
            {
                string answerText;
                var answerCut = false;
                try
                {
                    var answer = await client.SendAsync(new ChatRequest(system, user, Schema: ConceptPromptBuilder.TopicSchema(),
                        MaxOutputTokens: OutputFor(model.Model, roof), Effort: effort, Stream: true, Progress: progress), token).ConfigureAwait(false);
                    answerText = answer.Text;
                    Count(answer.Usage, answer.ReportedCostUsd);
                }
                catch (ProviderException ex) when (ex.Code is "truncated" or "incomplete" && ex.ChargedUsage is { } charged && ParsePartial(ex.PartialText, count).Count > 0)
                {
                    // Cut off after some topics were written: they were paid for, so the complete ones are shown.
                    logger.LogWarning("Topic suggestions were cut off ({Code}, stop reason {StopReason}, {Output} output tokens); keeping the complete topics before the cut",
                        ex.Code, ex.StopReason.Length > 0 ? ex.StopReason : "-", charged.Output);
                    answerText = ex.PartialText;
                    answerCut = true;
                    Count(charged, null);
                }
                catch (ProviderException ex) when (ex.ChargedUsage is { } charged)
                {
                    Count(charged, null);
                    throw;
                }

                var topics = answerCut ? ParsePartial(answerText, count) : Parse(answerText, count);
                if (topics.Count == 0 && !answerCut && !HasTopicList(answerText))
                {
                    // Not readable: asked again. A readable answer with no topic is an answer (the page says none came).
                    return new JsonAttempt<IReadOnlyList<string>>(null, answerText);
                }

                text = answerText;
                cut = answerCut;
                return new JsonAttempt<IReadOnlyList<string>>(topics, answerText);
            }, logger, cancellationToken).ConfigureAwait(false);
        }
        catch (ProviderException ex)
        {
            // A refused, cut or unreadable answer may still be billed: kept as a failed run (every attempt counted).
            run.ActualUsd = spent;
            run.CostExact = true;
            run.InputTokens = input;
            run.OutputTokens = output;
            run.Status = RunStatus.Failed;
            run.Error = ex.Code;
            run.FinishedAtUtc = clock.GetUtcNow();
            await KeepAsync(run).ConfigureAwait(false);
            logger.LogWarning("Topic suggestions failed ({Code}, stop reason {StopReason}, request {RequestId}, {Output} output tokens) after {Usd} USD", ex.Code,
                ex.StopReason.Length > 0 ? ex.StopReason : "-", ex.RequestId.Length > 0 ? ex.RequestId : "-", ex.ChargedUsage?.Output ?? 0, run.ActualUsd);
            throw;
        }
        catch (OperationCanceledException)
        {
            // Canceled while the call ran: the provider may bill the prompt (and what was written so far, which is not known here). The
            // prompt is kept as an estimated cost, so the month's spending does not miss the call.
            var prompt = costs.Tokens(system + user, language);
            run.InputTokens = input + prompt;
            run.ActualUsd = spent + costs.Exact(model.Model, new ChatUsage(prompt, 0, 0, 0));
            run.CostExact = false;
            run.Status = RunStatus.Canceled;
            run.Error = "canceled";
            run.FinishedAtUtc = clock.GetUtcNow();
            await KeepAsync(run).ConfigureAwait(false);
            logger.LogInformation("Topic suggestions canceled; about {Usd} USD counted for the prompt", run.ActualUsd);
            throw new TopicsCanceledException(run.ActualUsd);
        }

        void Count(ChatUsage usage, decimal? reported)
        {
            spent += costs.Exact(model.Model, usage, reported);
            input += usage.Input;
            output += usage.Output;
        }
        // The scope sentence only anchors the model to the channel before it lists topics; it is not shown, only logged.
        logger.LogDebug("Topic suggestions: the model's scope: {Scope}", Scope(text));
        var topics = parsed.Where(t => !earlier.Contains(TurkishFold.Fold(t))).ToList();
        var repeats = parsed.Count - topics.Count;
        run.ActualUsd = spent;
        run.CostExact = true;
        run.InputTokens = input;
        run.OutputTokens = output;
        run.Accepted = topics.Count;
        // A read answer whose every topic was a repeat is a successful call (only filtered here), not an unreadable one.
        run.Status = parsed.Count > 0 ? RunStatus.Succeeded : RunStatus.Failed;
        run.Error = parsed.Count > 0 ? string.Empty : "parse";
        run.FinishedAtUtc = clock.GetUtcNow();
        await KeepAsync(run).ConfigureAwait(false);
        var kept = await KeepSuggestionsAsync(profile.Id, topics, run.FinishedAtUtc.Value).ConfigureAwait(false);
        logger.LogInformation("Topic suggestions: {Count} of {Requested} topics ({Repeats} repeats dropped) from {Provider}/{Model} for {Usd} USD{Cut}", topics.Count,
            count, repeats, model.Model.Provider, model.Model.Id, run.ActualUsd, cut ? " (cut off)" : string.Empty);
        return new TopicSuggestions(kept, run.ActualUsd, run.CostExact, cut, repeats);
    }

    /// <summary>
    /// The complete topics of an answer that was cut off: every string item of the <c>"topics"</c> array whose closing quote arrived (the
    /// last, unfinished one is dropped); cleaned like <see cref="Parse"/>. A complete answer gives the same as <see cref="Parse"/>.
    /// </summary>
    public static IReadOnlyList<string> ParsePartial(string answer, int count)
    {
        // Thinking first: a reasoning model often drafts the list inside it, and the real answer comes after.
        var text = ModelJson.StripThinking(answer);
        var key = text.IndexOf("\"topics\"", StringComparison.Ordinal);
        var start = key < 0 ? -1 : text.IndexOf('[', key);
        if (start < 0)
        {
            return [];
        }

        var found = new List<string>();
        var at = start + 1;
        while (at < text.Length)
        {
            while (at < text.Length && (char.IsWhiteSpace(text[at]) || text[at] == ','))
            {
                at++;
            }

            if (at >= text.Length || text[at] != '"')
            {
                break;
            }

            var end = ClosingQuote(text, at + 1);
            if (end < 0)
            {
                break;
            }

            try
            {
                if (JsonNode.Parse(text[at..(end + 1)]) is JsonValue value && value.TryGetValue<string>(out var topic))
                {
                    found.Add(topic);
                }
            }
            catch (JsonException)
            {
                break;
            }

            at = end + 1;
        }

        return found.Select(t => TextClean.OneLine(t, TopicLimits.TopicMax))
            .Where(t => t.Length > 0)
            .DistinctBy(TurkishFold.Fold)
            .Take(count)
            .ToList();
    }

    /// <summary>Index of the quote that ends a JSON string starting at <paramref name="from"/> (escapes skipped); -1 when it never ends.</summary>
    private static int ClosingQuote(string text, int from)
    {
        for (var i = from; i < text.Length; i++)
        {
            if (text[i] == '\\')
            {
                i++;
            }
            else if (text[i] == '"')
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// The topics of an answer (<c>{"scope": "…", "topics": […]}</c>, also inside a code block; the scope is not needed here); short, one
    /// line each, no repeats, at most <paramref name="count"/> (the schema cannot carry the count: see <see cref="ConceptPromptBuilder.TopicSchema"/>).
    /// </summary>
    public static IReadOnlyList<string> Parse(string answer, int count)
    {
        // Read tolerantly (ModelJson: thinking, code fences and text around the JSON skipped, small mistakes repaired); a bare list counts too.
        var node = ModelJson.TryParse(answer);
        if ((node is JsonObject json ? json["topics"] : node) is not JsonArray items)
        {
            return [];
        }

        return items.Select(i => i is JsonValue value && value.TryGetValue<string>(out var topic) ? TextClean.OneLine(topic, TopicLimits.TopicMax) : string.Empty)
            .Where(t => t.Length > 0)
            .DistinctBy(TurkishFold.Fold)
            .Take(count)
            .ToList();
    }
    /// <summary>Whether the answer's JSON holds a topic list at all (an empty one too).</summary>
    private static bool HasTopicList(string answer)
    {
        var node = ModelJson.TryParse(answer);
        return (node is JsonObject json ? json["topics"] : node) is JsonArray;
    }

    private async Task KeepAsync(Run run)
    {
        try
        {
            await runs.AddAsync(run, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The topics are shown anyway; only the month's spending would miss this call.
            logger.LogError(ex, "The topic suggestion run could not be kept");
        }
    }

    /// <summary>
    /// The scope sentence the model wrote before the topics (empty when there is none): read from the answer as far as it arrived, so a cut
    /// answer gives it too.
    /// </summary>
    private static string Scope(string answer)
    {
        // Thinking first: a reasoning model often drafts the list inside it, and the real answer comes after.
        var text = ModelJson.StripThinking(answer);
        var key = text.IndexOf("\"scope\"", StringComparison.Ordinal);
        var colon = key < 0 ? -1 : text.IndexOf(':', key);
        var start = colon < 0 ? -1 : text.IndexOf('"', colon);
        var end = start < 0 ? -1 : ClosingQuote(text, start + 1);
        if (end < 0)
        {
            return string.Empty;
        }

        try
        {
            return JsonNode.Parse(text[start..(end + 1)]) is JsonValue value && value.TryGetValue<string>(out var scope)
                ? TextClean.OneLine(scope, ProfileLimits.ConceptTextMax)
                : string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    /// <summary>
    /// Marks the suggestions <paramref name="ids"/> as picked: a concept was made from each (release 3: it never comes again once that concept
    /// becomes a video; until then it is retryable through its concept).
    /// </summary>
    public Task MarkPickedAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        return ids.Count == 0 ? Task.CompletedTask : suggestions.MarkPickedAsync(ids, cancellationToken);
    }

    /// <summary>
    /// Keeps the new topics as the profile's suggestions (shown, not picked) and gives them back with their ids.
    /// The topics of one press are a tick apart, so they keep the answer's order.
    /// </summary>
    private async Task<IReadOnlyList<TopicSuggestion>> KeepSuggestionsAsync(Guid profileId, IReadOnlyList<string> topics, DateTimeOffset at)
    {
        var rows = topics.Select((t, i) => new TopicSuggestion { ProfileId = profileId, Text = t, CreatedAtUtc = at.AddTicks(i) })
            .ToList();
        try
        {
            await suggestions.AddAsync(rows, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The topics are shown anyway; only the next press would not know them.
            logger.LogError(ex, "The topic suggestions could not be kept");
        }

        return rows;
    }

    /// <summary>
    /// The prompt, and the folded texts a new topic must not equal (<see cref="TopicHistory.Blocked"/>: what became a video or was trashed for
    /// its topic). A suggestion that was only shown is not blocked; the newest of them go to the prompt as "recently shown" (not those that are
    /// already listed as retryable concepts or as picked).
    /// </summary>
    private async Task<(string System, string User, HashSet<string> Earlier)> PromptAsync(Profile profile, CatalogModel model, string focus, int count,
        string language, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var suggested = await suggestions.ListAsync(profile.Id, int.MaxValue, cancellationToken).ConfigureAwait(false);
        var history = await topicHistory.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
        var earlier = history.Blocked.ToHashSet(StringComparer.Ordinal);
        var listed = history.Retryable.SelectMany(c => new[] { c.Title, c.Topic }).Select(TurkishFold.Fold).Where(t => t.Length > 0)
            .ToHashSet(StringComparer.Ordinal);
        var shown = suggested.Where(s => s.Outcome == TopicOutcome.Shown && !earlier.Contains(TurkishFold.Fold(s.Text)) && !listed.Contains(TurkishFold.Fold(s.Text)))
            .DistinctBy(s => TurkishFold.Fold(s.Text), StringComparer.Ordinal)
            .Take(PromptMemoryLimits.ShownSent)
            .Select(s => s.Text)
            .ToList();
        var past = await memory.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
        var channel = await interest.ReadAsync(profile, cancellationToken).ConfigureAwait(false);
        // 0.1.72: the content kind's topic lines and the model's prompt mode (a small model on this computer gets the short prompt).
        var guide = guidance.For(profile, model, ContentKinds.PromptPart.Topics, language == ContentLanguages.Turkish ? ContentLanguages.Turkish : ContentLanguages.English);
        var prompt = ConceptPromptBuilder.BuildTopics(new TopicPromptInput(profile, language, focus ?? string.Empty, past, shown, count, guide, channel));
        logger.LogDebug("Topic prompt {Version}", prompt.Version);
        return (prompt.System, prompt.User, earlier);
    }
}
