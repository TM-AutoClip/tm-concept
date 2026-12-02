namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="DrawStyleDefinition"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IDrawStyleDefinition
{
    /// <summary>See <see cref="DrawStyleDefinition.Style"/>.</summary>
    DrawStyle Style { get; }

    /// <summary>See <see cref="DrawStyleDefinition.Key"/>.</summary>
    string Key { get; }

    /// <summary>See <see cref="DrawStyleDefinition.ImagePrompt"/>.</summary>
    string ImagePrompt { get; }

    /// <summary>See <see cref="DrawStyleDefinition.Drawing"/>.</summary>
    string Drawing { get; }

    /// <summary>See <see cref="DrawStyleDefinition.Craft"/>.</summary>
    string Craft { get; }

    /// <summary>See <see cref="DrawStyleDefinition.Texture"/>.</summary>
    StyleTexture Texture { get; }

    /// <summary>See <see cref="DrawStyleDefinition.PaletteId"/>.</summary>
    string PaletteId { get; }

    /// <summary>See <see cref="DrawStyleDefinition.PrefersImages"/>.</summary>
    bool PrefersImages { get; }

    /// <summary>See <see cref="DrawStyleDefinition.Transition"/>.</summary>
    string Transition { get; }

    /// <summary>The look's known mistakes (F12, 0.1.43; two to four short English sentences, empty for <see cref="DrawStyle.Auto"/>): the scene plan prompt lists them for the chosen style so the same mistake is not made again. No call is added.</summary>
    IReadOnlyList<string> Pitfalls { get; }

    /// <summary>The finishing layer of the look (F12, 0.1.43; <see cref="StyleFinish.None"/> for <see cref="DrawStyle.Auto"/> and for pixel art, whose look is its own buffer and would only be blurred by one).</summary>
    StyleFinish Finish { get; }

    /// <summary>Several transition families of the look (F13, 0.1.51; pixel art: dissolve, iris and blocks, in order of preference); empty = the single <see cref="Transition"/> (or none). Read through <see cref="Families"/>.</summary>
    IReadOnlyList<string> Transitions { get; }

    /// <summary>Every transition family of the look, in order of preference (<see cref="Transitions"/>, else <see cref="Transition"/>; empty = none).</summary>
    IReadOnlyList<string> Families { get; }

    /// <summary>How the scenes are adapted to a storytelling look (28 Nov 2026; English, empty for a plain look): the scene plan and the video code are told to turn the concept's lines into this look's scenes (the stick-figure narrator acts every line out). The concept itself is written for no style; the look is chosen on the video page per profile (<see cref="VideoLook"/>), so the adaptation happens while the video is made.</summary>
    string SceneGuidance { get; }

    /// <summary>The style is chosen per video (S7, B18; only <see cref="DrawStyle.Auto"/>, "AI chooses"): the image prompt call chooses a preset or describes one in its own words; until then the look has no drawing words, pitfalls, transition family or finishing layer of its own.</summary>
    bool ChosenPerVideo { get; }

    /// <summary>The word being said grows a little in highlighted subtitles (<see cref="WordHighlight"/>; the bold cartoon looks).</summary>
    bool HighlightGrows { get; }

    /// <summary>The word being said glows in the accent in highlighted subtitles (<see cref="WordHighlight"/>; neon, hologram, terminal).</summary>
    bool HighlightGlows { get; }

    /// <summary>The app's drawer lays the pixel grid and colour ramps over it (<see cref="Render.RenderPixelBuilder"/>; pixel art).</summary>
    bool PixelGrid { get; }
}
