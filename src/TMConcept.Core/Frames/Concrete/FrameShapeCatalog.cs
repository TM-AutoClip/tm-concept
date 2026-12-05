namespace TMConcept.Core.Frames;

/// <summary>The picture shapes from DI (0.1.71); the first shape by format is the fallback of a format without its own.</summary>
public sealed class FrameShapeCatalog : IFrameShapeCatalog
{
    private readonly IReadOnlyList<IFrameShape> _shapes;

    /// <summary>Takes every shape; at least one is needed.</summary>
    public FrameShapeCatalog(IEnumerable<IFrameShape> shapes)
    {
        ArgumentNullException.ThrowIfNull(shapes);
        _shapes = shapes.OrderBy(s => s.Format).ToList();
        if (_shapes.Count == 0)
        {
            throw new ArgumentException("No frame shape is registered.", nameof(shapes));
        }
    }

    /// <inheritdoc />
    public IFrameShape Of(int width, int height) => _shapes.FirstOrDefault(s => s.Fits(width, height)) ?? _shapes[0];

    /// <inheritdoc />
    public IFrameShape Of(Profiles.VideoFormat format) => _shapes.FirstOrDefault(s => s.Format == format) ?? _shapes[0];

    /// <inheritdoc />
    public IReadOnlyList<IFrameShape> All => _shapes;

    /// <inheritdoc />
    public VideoFrame Frame(int width, int height) => new(Of(width, height), width, height);
}
