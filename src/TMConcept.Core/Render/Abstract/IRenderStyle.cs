namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderStyle"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderStyle
{
    /// <summary>The colours (only these may be used).</summary>
    RenderColors Colors { get; }

    /// <summary>The font family (CSS <c>font-family</c>; the app copies its files into the project's <c>fonts/</c> folder).</summary>
    string Font { get; }

    /// <summary>The regular font file, relative to the project (<c>fonts/FiraSans-Regular.ttf</c>).</summary>
    string FontRegular { get; }

    /// <summary>The bold font file, relative to the project; empty for a single-weight font.</summary>
    string FontBold { get; }

    /// <summary>Every file of the font with its weight and style (regular, bold, italic, bold italic: the ones it has).</summary>
    List<RenderFontFace> Faces { get; }

    /// <summary>CSS weight of on-screen text (400 or 700).</summary>
    int TextWeight { get; }

    /// <summary>CSS weight of titles (700 unless the template chose another weight).</summary>
    int TitleWeight { get; }

    /// <summary>CSS style of every text: "normal" or "italic".</summary>
    string TextStyle { get; }

    /// <summary>The outline and shadow colour of readable text (opposite to the text colour, <see cref="Styles.VideoStyle.ReadableText"/>); empty when the template has it off. The app's page style and helpers put it on every text.</summary>
    string Outline { get; }

    /// <summary>How much stronger the outline and shadow of readable text are drawn (0.1.25, <see cref="Styles.TextBackdrop"/>): 1 normally, more when the scene images leave the text too little contrast or are busy; from <see cref="Styles.TextBackdrop.BackdropBoost"/> on the engines add a soft halo behind the text. Absent (1) in the input of older videos.</summary>
    double OutlineBoost { get; }

    /// <summary>How titles look: plain, band, outline, underline or boxed.</summary>
    string TitleStyle { get; }

    /// <summary>Title anchor inside the safe area, 0 = left, 0.5 = centre, 1 = right.</summary>
    double TitleX { get; }

    /// <summary>Title anchor inside the safe area, 0 = top, 0.5 = middle, 1 = bottom.</summary>
    double TitleY { get; }

    /// <summary>The drawing style (<see cref="Styles.DrawStyleDefinition.Key"/>: flat, stick-figure, line-art, … or auto).</summary>
    string DrawStyle { get; }

    /// <summary>The texture the app lays over the picture (0.1.32: paper, grain, scanlines, halftone or grid; empty = none). The app's page draws it, the code never does.</summary>
    string Texture { get; }

    /// <summary>The finishing layer of the app's drawer (F12, 0.1.43, <see cref="RenderFinish"/>): paper tooth, grain, vignette, glow, shadow and boil drawn on one canvas over the scenes. Null (and absent from the file) when the template has it off, for code written by a model and in the input of older videos: then nothing is drawn.</summary>
    RenderFinish? Finish { get; }

    /// <summary>The pixel layer of the app's drawer (F13, 0.1.51, <see cref="RenderPixel"/>): only for the pixel art style; null (and absent from the file) for every other style and in the input of older videos.</summary>
    RenderPixel? Pixel { get; }

    /// <summary>How much moves: calm, normal or lively.</summary>
    string Motion { get; }

    /// <summary>Subtitles are burned in afterwards (keep the bottom free).</summary>
    bool Subtitles { get; }

    /// <summary>The app draws a progress bar along the top edge.</summary>
    bool ProgressBar { get; }

    /// <summary>Safe margin on every side, as a fraction of the shorter side.</summary>
    double SafeMargin { get; }

    /// <summary>Space kept free at the bottom, as a fraction of the height (the subtitles' place when they are on).</summary>
    double SafeBottom { get; }

    /// <summary>Seconds at the end that the app's closing card covers (0 = none): no new text should start there.</summary>
    double EndCardSeconds { get; }
}
