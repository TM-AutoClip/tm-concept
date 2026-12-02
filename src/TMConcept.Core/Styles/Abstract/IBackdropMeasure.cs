namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="BackdropMeasure"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IBackdropMeasure
{
    /// <summary>Mean relative luminance of the region (WCAG 2: 0 = black, 1 = white).</summary>
    double Luminance { get; }

    /// <summary>Contrast ratio of the text colour against the region's mean luminance (1 to 21).</summary>
    double Contrast { get; }

    /// <summary>Share of the pixels whose own contrast with the text colour is below <see cref="TextBackdrop.LowContrast"/> (0–1).</summary>
    double LowContrastShare { get; }

    /// <summary>Mean brightness change between neighbouring pixels (0 = flat, about 0.3 = noise): how busy the region is.</summary>
    double Busyness { get; }
}
