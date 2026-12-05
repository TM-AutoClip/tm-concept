namespace TMConcept.Core.Frames;

/// <summary>The picture shapes from DI (0.1.71): the one of a size and the one of a profile format.</summary>
public interface IFrameShapeCatalog
{
    /// <summary>The shape of a <paramref name="width"/>×<paramref name="height"/> picture (the first that fits by <see cref="IFrameShape.Fits"/>).</summary>
    IFrameShape Of(int width, int height);

    /// <summary>The shape of a profile format; an unknown value reads as the first shape.</summary>
    IFrameShape Of(Profiles.VideoFormat format);

    /// <summary>Every shape, ordered by format (plan 0.1.90: a profile carries a length for each).</summary>
    IReadOnlyList<IFrameShape> All { get; }

    /// <summary>The frame of a <paramref name="width"/>×<paramref name="height"/> picture with its shape.</summary>
    VideoFrame Frame(int width, int height);
}
