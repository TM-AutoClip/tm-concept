using TMConcept.Core.Subtitles;

namespace TMConcept.Core.Styles;

/// <summary>The contract of <see cref="WordHighlight"/>: the word highlight of the subtitles.</summary>
public interface IWordHighlight
{
    /// <summary>How large the highlighted word grows, in percent (100 = it does not grow).</summary>
    int GrowPercent(IVideoSettings? style);

    /// <summary>Whether the highlighted word grows with <paramref name="drawStyle"/>.</summary>
    bool Grows(DrawStyle drawStyle);

    /// <summary>The steps of a cue: one per word, the word between <paramref name="on"/> and <paramref name="off"/>.</summary>
    IReadOnlyList<(long StartMs, long EndMs, string Text)> Steps(SubtitleCue cue, string on, string off);

    /// <summary>The tags that turn the highlight on and off.</summary>
    (string On, string Off) Tags(ILookSettings style, VideoPalette palette, SubtitleEdge edge);
}
