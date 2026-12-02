using TMConcept.Core.References;

namespace TMConcept.Core.Channels;

/// <summary>The read side of <see cref="ChannelInspiration"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IChannelInspiration
{
    /// <summary>See <see cref="ChannelInspiration.Listing"/>.</summary>
    ChannelListing Listing { get; }

    /// <summary>See <see cref="ChannelInspiration.Facts"/>.</summary>
    ChannelFacts Facts { get; }

    /// <summary>See <see cref="ChannelInspiration.Tempo"/>.</summary>
    ReferenceTempoProfile? Tempo { get; }

    /// <summary>See <see cref="ChannelInspiration.Measured"/>.</summary>
    int Measured { get; }

    /// <summary>See <see cref="ChannelInspiration.Failed"/>.</summary>
    int Failed { get; }

    /// <summary>See <see cref="ChannelInspiration.PhotoFile"/>.</summary>
    string? PhotoFile { get; }

    /// <summary>See <see cref="ChannelInspiration.Folder"/>.</summary>
    string Folder { get; }
}
