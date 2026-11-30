namespace TMConcept.Core.Lengths;

/// <summary>The video lengths from DI (release 4); at least one is needed.</summary>
public sealed class VideoLengthCatalog : IVideoLengthCatalog
{
    private readonly IReadOnlyList<IVideoLength> _lengths;

    /// <summary>Takes every length (in any order).</summary>
    public VideoLengthCatalog(IEnumerable<IVideoLength> lengths)
    {
        ArgumentNullException.ThrowIfNull(lengths);
        _lengths = lengths.OrderBy(l => l.FromSeconds).ToList();
        if (_lengths.Count == 0)
        {
            throw new ArgumentException("No video length is registered.", nameof(lengths));
        }
    }

    /// <inheritdoc />
    public IVideoLength Of(int seconds) => _lengths.LastOrDefault(l => seconds >= l.FromSeconds) ?? _lengths[0];
}
