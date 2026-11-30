namespace TMConcept.Core.ContentKinds;

/// <summary>A person's life: the turning points, never invented words or scenes.</summary>
public sealed class BiographyContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.Biography;

    /// <inheritdoc />
    public override int Order => 50;
}
