namespace TMConcept.Core.Concepts;

/// <summary>"Konu öner" (<see cref="TopicBrief"/>): 1-3 concepts per ticked topic (release 3), in order; no extra request.</summary>
public sealed class TopicConceptSource : ConceptSourceBase<TopicBrief>
{
    /// <inheritdoc />
    public override ConceptSourceKind Kind => ConceptSourceKind.Topics;

    /// <inheritdoc />
    protected override Task<ConceptSourceBatch> PrepareAsync(TopicBrief brief, ConceptSourceRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(new ConceptSourceBatch(brief.ExtraPrompt, brief.Topics(request.Offset, request.Size)) { Slots = brief.Slots(request.Offset, request.Size) });
}
