namespace TMConcept.Core.Videos;

/// <summary>
/// How much to draw. Up to v6 the scene's idea could be shown "as shapes, icons, maps, timelines … or the given image", with no limit:
/// Opus 5.5 (effort high, HyperFrames) then hand-drew an SVG illustration for every scene in absolute 1080×1920 coordinates on top of the
/// generated image. On 10-11 Nov 2026 the code calls used 34k-64k output tokens (one cut at the 64k budget after 585 s), about 78 % of it
/// thinking (planning geometry and checking the rules), while the code itself was only 27-37 KB (475-707 lines, ~8-11k tokens). 12 (0.1.32):
/// motion that tells, entrance length caps, an effect budget and a moving hook.
/// </summary>
public sealed class CodeDesignSection : VideoCodePromptSectionBase
{
    private const string DesignRule = """
        When a scene has an image, the image is the main visual: show it full frame with a slow zoom or pan and put at most a few simple
        accent shapes over it. Draw illustrations (more than a few accents) only for scenes without an image, at most about 10 simple elements per scene. Place everything as
        fractions of width and height, never as hand-tuned pixel coordinates. Write one shared set of helpers and one layout used by every
        scene; no separate drawing function per scene. Keep the whole file under about 400 lines. Do not plan exact geometry at length:
        prefer simple, robust layouts.
        Motion that tells: at least two thirds of the scenes move in a way that belongs to their idea (a path drawing on, an object travelling,
        a number counting, a part being revealed), never decoration that ignores the picture. Entrances stay short (a pop at most 0.45 s, a
        fade at most 0.8 s, a slide at most 0.9 s), at most three accent effects per scene, and the first 3 seconds already move.
        """;

    /// <inheritdoc />
    public override int Order => 40;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => DesignRule;
}
