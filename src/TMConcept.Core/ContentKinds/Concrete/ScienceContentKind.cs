namespace TMConcept.Core.ContentKinds;

/// <summary>Science: how sure a finding is, scale and process drawings.</summary>
public sealed class ScienceContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.Science;

    /// <inheritdoc />
    public override int Order => 20;
}
