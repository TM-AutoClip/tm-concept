namespace TMConcept.Core.ContentKinds;

/// <summary>Mysteries and unsolved cases: what is known, what is claimed, what is open.</summary>
public sealed class MysteryContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.Mystery;

    /// <inheritdoc />
    public override int Order => 60;
}
