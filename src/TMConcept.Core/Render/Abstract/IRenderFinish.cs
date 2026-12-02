namespace TMConcept.Core.Render;

/// <summary>The read side of <see cref="RenderFinish"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IRenderFinish
{
    /// <summary>The seed of the layer's randomness (from the style and the video's title).</summary>
    long Seed { get; }

    /// <summary>Paper tooth.</summary>
    double Tooth { get; }

    /// <summary>Film grain (12 changes a second).</summary>
    double Grain { get; }

    /// <summary>Darker corners.</summary>
    double Vignette { get; }

    /// <summary>Soft glow of the accent colour.</summary>
    double Bloom { get; }

    /// <summary>Drop shadow by depth.</summary>
    double Shadow { get; }

    /// <summary>Trembling in 12 steps a second.</summary>
    double Boil { get; }

    /// <summary>The boil's offsets: 12 x, y pairs (24 numbers from −1 to 1); empty when <see cref="Boil"/> is 0.</summary>
    List<double> Steps { get; }
}
