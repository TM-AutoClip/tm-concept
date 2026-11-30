namespace TMConcept.Core.ContentKinds;

/// <summary>History: the lines every prompt had for history until 0.1.71 (legend and fact, maps of the past, period details) live here now.</summary>
public sealed class HistoryContentKind : ContentKindBase
{
    /// <inheritdoc />
    public override string Id => ContentKindIds.History;

    /// <inheritdoc />
    public override int Order => 10;
}
