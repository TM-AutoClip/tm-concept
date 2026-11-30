namespace TMConcept.Core.ContentKinds;

/// <summary>Nature and animals: behaviour, habitats and life cycles.</summary>
public sealed class NatureContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.Nature;

    /// <inheritdoc />
    public override int Order => 40;
}
