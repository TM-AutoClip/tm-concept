namespace TMConcept.Core.Images;

/// <summary>The read side of <see cref="ImagePromptExtras"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IImagePromptExtras
{
    /// <summary>See <see cref="ImagePromptExtras.Narration"/>.</summary>
    IReadOnlyList<string> Narration { get; }

    /// <summary>See <see cref="ImagePromptExtras.Channel"/>.</summary>
    string Channel { get; }

    /// <summary>See <see cref="ImagePromptExtras.Kind"/>.</summary>
    string Kind { get; }

    /// <summary>See <see cref="ImagePromptExtras.Palette"/>.</summary>
    string Palette { get; }

    /// <summary>See <see cref="ImagePromptExtras.Music"/>.</summary>
    bool Music { get; }

    /// <summary>See <see cref="ImagePromptExtras.Look"/>.</summary>
    string Look { get; }

    /// <summary>See <see cref="ImagePromptExtras.MusicGuide"/>.</summary>
    TMConcept.Core.Music.IMusicGuide? MusicGuide { get; }
}
