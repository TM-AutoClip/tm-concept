namespace TMConcept.Core.ContentKinds;

/// <summary>Commentary on current events: dated facts, opinion marked as opinion.</summary>
public sealed class CommentaryContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.Commentary;

    /// <inheritdoc />
    public override int Order => 80;
}
