using TMConcept.Core.Media;

namespace TMConcept.Core.Styles;

/// <summary>The contract of <see cref="TextBackdrop"/>: readable text where it matters (what is behind text, measured, and what it needs).</summary>
public interface ITextBackdrop
{
    /// <summary>Measures <paramref name="pixels"/> against the text colour <paramref name="textHex"/>.</summary>
    BackdropMeasure Measure(FramePixels pixels, string textHex);

    /// <summary>What text needs over a measured region.</summary>
    TextBackdropNeed Need(BackdropMeasure measure);

    /// <summary>The on-screen outline and shadow boost of a need.</summary>
    double Boost(TextBackdropNeed need);

    /// <summary>The region of the subtitles in a video of <paramref name="width"/> × <paramref name="height"/>.</summary>
    FrameRegion SubtitleRegion(int width, int height);

    /// <summary>Which of <paramref name="count"/> subtitles are sampled.</summary>
    IReadOnlyList<int> SampleIndexes(int count);

    /// <summary>Every subtitle's need from the sampled ones (an unsampled one takes its nearest neighbour's).</summary>
    IReadOnlyList<TextBackdropNeed> Spread(int count, IReadOnlyDictionary<int, TextBackdropNeed> sampled);
}
