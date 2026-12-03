using TMConcept.Core.Media;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// ffprobe for music pieces (music 1): each piece reads as the length the test gives for its file (by default none can be read, so a piece
/// counts as long as it was asked). Nothing else is done.
/// </summary>
internal sealed class FakePieceLengths(Func<string, double?>? seconds = null) : IMediaTools
{
    /// <inheritdoc />
    public IReadOnlyList<string> RequiredComponents { get; } = [];

    /// <inheritdoc />
    public Task MuxAsync(string folder, MuxRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<long?> AudioDurationAsync(string file, CancellationToken cancellationToken) =>
        Task.FromResult(seconds?.Invoke(file) is { } s ? (long?)(long)Math.Round(s * 1000) : null);

    /// <inheritdoc />
    public Task<bool> ThumbnailAsync(string video, string jpeg, CancellationToken cancellationToken) => throw new NotSupportedException();

    /// <inheritdoc />
    public Task<IReadOnlyList<FramePixels?>> SampleAsync(string file, IReadOnlyList<long> atMs, FrameRegion region, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
