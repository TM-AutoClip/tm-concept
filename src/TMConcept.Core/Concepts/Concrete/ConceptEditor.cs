using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Costs;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Core.Providers;
using TMConcept.Core.Runs;
using TMConcept.Core.Text;

namespace TMConcept.Core.Concepts;

/// <summary>
/// AI edit of one concept (10 Nov 2026, the developer: "I press Edit, give an extra prompt, the story goes together with my prompt and the
/// model edits it"): ONE chat call with the profile's concept-step model and effort (resolved like concept generation) and the prompt of
/// <see cref="ConceptPromptBuilder.BuildEdit"/> (the channel, the current title, summary and content with the user's placeholders, the
/// user's wish), streamed and cancelable. The answer has the format of concept generation, so <see cref="ConceptResponseParser"/> reads
/// it; the first complete concept is the result. Nothing is saved here: the page shows the result in the editor and the user saves it.
/// The call is a run of its own (<see cref="RunKind.ConceptEdit"/>), so the month's spending counts it, also when it fails after being
/// billed; the run names the concept (0.1.25), so the video made from it lists what its edits cost. A cut-off answer (max_tokens) or one without a readable concept changes nothing: a half concept is no edit. The instruction is
/// kept as one of the profile's wishes (<see cref="KeepWishAsync"/>; <see cref="IConceptWishStore"/>, the newest
/// <see cref="PromptMemoryLimits.WishesKept"/>) only when the page saves the edited text: new concepts apply it from the start (the
/// developer, 10 Nov 2026), and an edit the user cancels or throws away leaves no wish behind.
/// </summary>
public sealed class ConceptEditor(IRunStore runs, IConceptWishStore wishes, IChatClientFactory chats, ICostCalculator costs,
    TimeProvider clock, PromptStyles.IPromptGuidance guidance, IJsonAnswerRetry retry, IConceptOutputBudget outputBudget,
    IConceptResponseParser responseParser, Profiles.IContentLanguageProvider languages, ILogger<ConceptEditor> logger, IEditPrompts prompts,
    Videos.IJobShape shape) : IConceptEditor
{
    /// <summary>The estimate of one edit of <paramref name="concept"/> (its content read) with <paramref name="model"/> at <paramref name="effort"/>.</summary>
    public Task<CostEstimate> EstimateAsync(Profile profile, Concept concept, string instruction, CatalogModel model, string effort,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        cancellationToken.ThrowIfCancellationRequested();
        var prompt = Prompt(profile, concept, instruction, model);
        var (low, high) = OutputRange(profile, concept, model, effort);
        return Task.FromResult(costs.EstimateChat(model, costs.Tokens(prompt.System + prompt.User, profile.ContentLanguage), 0, low, high));
    }

    /// <summary>
    /// Asks for the edited concept; <paramref name="progress"/> gets the call's steps (sent, thinking, writing, done).
    /// </summary>
    public async Task<ConceptEditResult> EditAsync(Profile profile, Concept concept, string instruction, ResolvedModel model,
        IProgress<ChatProgress>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(concept);
        ArgumentNullException.ThrowIfNull(model);
        var prompt = Prompt(profile, concept, instruction, model.Model);
        var (low, high) = OutputRange(profile, concept, model.Model, model.Effort);
        var estimate = costs.EstimateChat(model.Model, costs.Tokens(prompt.System + prompt.User, profile.ContentLanguage), 0, low, high);
        var run = new Run
        {
            ProfileId = profile.Id,
            ConceptId = concept.Id,
            Kind = RunKind.ConceptEdit,
            Provider = model.Model.Provider,
            Model = model.Model.Id,
            KeyLabel = model.Key.Label,
            Requested = 1,
            ExtraPrompt = instruction.Trim(),
            EstimateMinUsd = estimate.MinUsd,
            EstimateMaxUsd = estimate.MaxUsd,
            StartedAtUtc = clock.GetUtcNow(),
        };
        var maxTokens = outputBudget.MaxOutputTokens(model.Model);
        logger.LogInformation("AI edit of concept #{Number} with {Provider}/{Model}, max_tokens {MaxTokens}, effort {Effort}", concept.Number,
            model.Model.Provider, model.Model.Id, maxTokens, model.Effort.Length > 0 ? model.Effort : "automatic");
        // An answer without a readable concept is asked again (the same request, at most twice; JsonAnswerRetry), every attempt counted.
        // A cut-off answer is not asked again: a half concept is no edit.
        var client = chats.Create(model.Model, model.Key.Secret);
        ConceptParseResult parsed;
        try
        {
            parsed = await retry.RunAsync($"AI edit of concept #{concept.Number}", async (_, token) =>
            {
                var answer = await client.SendAsync(new ChatRequest(prompt.System, prompt.User, Schema: prompt.Schema,
                    MaxOutputTokens: maxTokens, Effort: model.Effort, Stream: true, Progress: progress), token).ConfigureAwait(false);
                run.ActualUsd += costs.Exact(model.Model, answer.Usage, answer.ReportedCostUsd);
                run.InputTokens += answer.Usage.Input;
                run.CachedTokens += answer.Usage.CacheRead;
                run.CacheWriteTokens += answer.Usage.CacheWrite;
                run.OutputTokens += answer.Usage.Output;
                var read = responseParser.Parse(answer.Text);
                foreach (var problem in read.Problems)
                {
                    logger.LogWarning("AI edit of concept #{Number}: {Problem}", concept.Number, problem);
                }

                if (read.Truncated)
                {
                    throw new ProviderException("The edited concept was cut off.") { Code = "incomplete" };
                }

                return new JsonAttempt<ConceptParseResult>(read.Concepts.Count > 0 ? read : null, answer.Text);
            }, logger, cancellationToken).ConfigureAwait(false);
        }
        catch (ProviderException ex)
        {
            // A cut-off, refused or unreadable answer may still be billed: kept as a failed run; the concept stays as it was.
            run.ActualUsd += ex.ChargedUsage is { } charged ? costs.Exact(model.Model, charged) : 0;
            run.InputTokens += ex.ChargedUsage?.Input ?? 0;
            run.OutputTokens += ex.ChargedUsage?.Output ?? 0;
            return await FailAsync(run, ex.Code, true).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Canceled while the call ran: the provider may bill the prompt (and what was written so far, which is not known here). The
            // prompt is kept as an estimated cost, so the month's spending does not miss the call.
            var input = costs.Tokens(prompt.System + prompt.User, profile.ContentLanguage);
            run.InputTokens += input;
            run.ActualUsd += costs.Exact(model.Model, new ChatUsage(input, 0, 0, 0));
            return await FailAsync(run, "canceled", false).ConfigureAwait(false);
        }
        run.Accepted = 1;
        run.Status = RunStatus.Succeeded;
        run.CostExact = true;
        run.FinishedAtUtc = clock.GetUtcNow();
        await KeepAsync(run).ConfigureAwait(false);
        logger.LogInformation("AI edit of concept #{Number}: done with {Provider}/{Model}, {Output} output tokens, {Usd} USD", concept.Number,
            model.Model.Provider, model.Model.Id, run.OutputTokens, run.ActualUsd);
        return new ConceptEditResult(parsed.Concepts[0], run.ActualUsd, true, string.Empty);
    }

    private async Task<ConceptEditResult> FailAsync(Run run, string code, bool exact)
    {
        run.CostExact = exact;
        run.Status = code == "canceled" ? RunStatus.Canceled : RunStatus.Failed;
        run.Error = code;
        run.FinishedAtUtc = clock.GetUtcNow();
        await KeepAsync(run).ConfigureAwait(false);
        logger.LogWarning("AI edit failed ({Code}) after {Usd} USD{Estimated}; the concept is unchanged", code, run.ActualUsd, exact ? string.Empty : " (estimated)");
        return new ConceptEditResult(null, run.ActualUsd, exact, code);
    }

    /// <summary>
    /// Output tokens of one edit, low and high end (thinking included): the rewritten concept is about as long as the current one or as the
    /// target length asks, whichever is longer, times the thinking share of the effort; never more than max_tokens.
    /// </summary>
    private (long Low, long High) OutputRange(Profile profile, Concept concept, CatalogModel model, string effort)
    {
        var visible = Math.Max(outputBudget.TokensPerConcept(profile.ContentLanguage, shape.SecondsOf(new Videos.JobShapeSource(profile, concept))),
            costs.Tokens(concept.Title + concept.Summary + concept.Content, profile.ContentLanguage));
        var (low, high) = outputBudget.ThinkingShare(model, effort ?? string.Empty);
        var roof = outputBudget.MaxOutputTokens(model);
        return ((long)Math.Min(visible * low, roof), (long)Math.Min(visible * high, roof));
    }

    private ConceptPrompt Prompt(Profile profile, Concept concept, string instruction, CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(concept);
        return prompts.BuildEdit(new ConceptEditPromptInput(profile, concept.Title, concept.Summary, concept.Content, instruction ?? string.Empty,
            guidance.For(profile, concept, model, ContentKinds.PromptPart.Concept, languages.PromptLanguage(profile.ContentLanguage))));
    }

    /// <summary>
    /// Keeps the instruction of an AI edit whose result the user saved as one of the profile's wishes; a failure is only logged (the save
    /// itself went through).
    /// </summary>
    public async Task KeepWishAsync(Guid profileId, string instruction)
    {
        var text = TextClean.OneLine(instruction, ConceptLimits.ExtraPromptMax);
        if (text.Length == 0)
        {
            return;
        }

        try
        {
            await wishes.AddAsync(new ConceptWish { ProfileId = profileId, Text = text, CreatedAtUtc = clock.GetUtcNow() }, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The edit is shown anyway; only the next concepts would not know this wish.
            logger.LogError(ex, "The AI edit's wish could not be kept");
        }
    }

    private async Task KeepAsync(Run run)
    {
        try
        {
            await runs.AddAsync(run, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The result is shown anyway; only the month's spending would miss this call.
            logger.LogError(ex, "The AI edit run could not be kept");
        }
    }
}
