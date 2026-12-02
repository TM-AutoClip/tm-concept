namespace TMConcept.Core.Styles;

/// <summary>
/// The drawing styles from DI (S7 of the code layout report, B18): every <see cref="DrawStyleDefinition"/> of <see cref="DrawStyles"/>, the
/// one of a value or a render key, and the ones the model may choose from for a look chosen per video.
/// </summary>
public interface IDrawStyleCatalog
{
    /// <summary>Every style, in the order of the video page's look choice.</summary>
    IReadOnlyList<DrawStyleDefinition> All { get; }

    /// <summary>The styles the model may choose from (every style but the one chosen per video).</summary>
    IReadOnlyList<DrawStyleDefinition> Choosable { get; }

    /// <summary>The definition of <paramref name="style"/> (an unknown value reads as <see cref="DrawStyle.Flat"/>).</summary>
    DrawStyleDefinition Of(DrawStyle style);

    /// <summary>The definition with the render key <paramref name="key"/> ("pencil-sketch"); null when there is none (and for "auto").</summary>
    DrawStyleDefinition? FindKey(string? key);

    /// <summary>The scene guidance of the style with the render token <paramref name="key"/> ("stick-figure"); empty when there is none.</summary>
    string SceneGuidanceOfKey(string? key);
}
