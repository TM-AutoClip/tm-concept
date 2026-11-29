namespace TMConcept.Core.Styles;

/// <summary>The drawing styles of <see cref="DrawStyles"/> as a DI service (S7, B18).</summary>
public sealed class DrawStyleCatalog : IDrawStyleCatalog
{
    /// <inheritdoc />
    public IReadOnlyList<DrawStyleDefinition> All => DrawStyles.All;

    /// <inheritdoc />
    public IReadOnlyList<DrawStyleDefinition> Choosable { get; } = DrawStyles.Choosable.ToList();

    /// <inheritdoc />
    public DrawStyleDefinition Of(DrawStyle style) => DrawStyles.Of(style);

    /// <inheritdoc />
    public DrawStyleDefinition? FindKey(string? key) => DrawStyles.FindKey(key);
}
