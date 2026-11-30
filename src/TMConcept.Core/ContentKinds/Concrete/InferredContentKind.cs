namespace TMConcept.Core.ContentKinds;

/// <summary>No kind chosen: the model takes the kind from the channel content and applies the rules that fit it (every profile made before 0.1.72).</summary>
public sealed class InferredContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.Inferred;

    /// <inheritdoc />
    public override string LabelKey => "auto";

    /// <inheritdoc />
    public override int Order => 0;

    /// <inheritdoc />
    protected override string File => "inferred";
}
