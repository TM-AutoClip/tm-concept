namespace TMConcept.Core.ContentKinds;

/// <summary>Technology: how a thing works, its parts and its steps.</summary>
public sealed class TechnologyContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.Technology;

    /// <inheritdoc />
    public override int Order => 30;
}
