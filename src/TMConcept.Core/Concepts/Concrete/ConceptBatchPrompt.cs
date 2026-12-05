using TMConcept.Core.ConceptTypes;
using TMConcept.Core.Costs;
using TMConcept.Core.Profiles;
using TMConcept.Core.PromptStyles;

namespace TMConcept.Core.Concepts;

/// <summary>
/// The prompt of a concept batch (0.1.88, big classes 3: moved unchanged out of <see cref="ConceptGenerator"/>): every prompt carries the
/// profile's content kind and the model's prompt mode (<see cref="IPromptGuidance"/>, 0.1.72) and the concept types (release 3); the brief's
/// source fills each batch (its extra request, topics and, for documents, the passages that fit next to that prompt and the batch's output).
/// </summary>
public sealed class ConceptBatchPrompt(IConceptPrompts prompts, ICostCalculator costs, IConceptOutputBudget outputBudget, IPromptGuidance guidance,
    IConceptTypeCatalog conceptTypes, IContentLanguageProvider languages) : IConceptBatchPrompt
{
    /// <inheritdoc />
    public PromptGuide Guide(Profile profile, Models.CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return guidance.For(profile, null, model, ContentKinds.PromptPart.Concept, languages.PromptLanguage(profile.ContentLanguage));
    }

    /// <inheritdoc />
    public ConceptTypeGuide Types(Profile profile, ConceptBrief brief)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(brief);
        return conceptTypes.Guide(brief.ConceptType, languages.PromptLanguage(profile.ContentLanguage));
    }

    /// <inheritdoc />
    /// <remarks>
    /// The size is smaller than asked when the source could fit only that many next to its material; <paramref name="used"/>: what earlier
    /// batches of the run sent.
    /// </remarks>
    public async Task<(ConceptPrompt Prompt, ConceptSourceBatch Batch, int MaxOutput, int Size)> PrepareAsync(IConceptSource source, ConceptPromptInput input,
        ConceptBrief brief, Models.CatalogModel model, int offset, double perConceptHigh, bool estimate, IReadOnlySet<Guid>? used,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(input);
        var bare = prompts.Build(input);
        var language = input.Profile.ContentLanguage;
        var roof = outputBudget.MaxOutputTokens(model);
        var request = new ConceptSourceRequest(input.Profile, brief, model, offset, input.Count, costs.Tokens(bare.System, language) + costs.Tokens(bare.User, language),
            (long)Math.Ceiling(input.Count * perConceptHigh), roof, estimate, used);
        var batch = await source.PrepareAsync(request, cancellationToken).ConfigureAwait(false);
        var size = batch.Size is { } fitted ? Math.Clamp(fitted, 1, input.Count) : input.Count;
        var prompt = prompts.Build(input with
        {
            Count = size,
            ExtraPrompt = batch.ExtraPrompt,
            Topics = batch.Topics,
            Slots = batch.Slots,
            Grounding = batch.Grounding ?? input.Grounding,
        });
        return (prompt, batch, batch.MaxOutputTokens is { } lower ? Math.Min(lower, roof) : roof, size);
    }
}
