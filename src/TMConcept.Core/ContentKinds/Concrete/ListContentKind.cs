namespace TMConcept.Core.ContentKinds;

/// <summary>Ranked lists: one item per scene, a clear order and a reason for it.</summary>
public sealed class ListContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.List;

    /// <inheritdoc />
    public override int Order => 70;
}
