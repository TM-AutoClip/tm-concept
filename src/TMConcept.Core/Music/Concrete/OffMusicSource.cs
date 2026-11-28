using TMConcept.Core.Styles;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Music;

/// <summary>No music (the default; the video sounds as before 0.1.44).</summary>
public sealed class OffMusicSource : MusicSourceHandlerBase
{
    /// <inheritdoc />
    public override MusicSource Source => MusicSource.Off;

    /// <inheritdoc />
    public override int Order => 0;

    /// <inheritdoc />
    public override MusicInputs Inputs => MusicInputs.None;

    /// <inheritdoc />
    public override Task<PreparedMusic?> PrepareAsync(VideoMusic music, string work, CancellationToken cancellationToken) =>
        Task.FromResult<PreparedMusic?>(null);
}
