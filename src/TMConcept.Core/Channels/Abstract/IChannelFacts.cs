using TMConcept.Core.Profiles;

namespace TMConcept.Core.Channels;

/// <summary>The read side of <see cref="ChannelFacts"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IChannelFacts
{
    /// <summary>See <see cref="ChannelFacts.TargetSeconds"/>.</summary>
    int? TargetSeconds { get; }

    /// <summary>See <see cref="ChannelFacts.Format"/>.</summary>
    VideoFormat? Format { get; }

    /// <summary>See <see cref="ChannelFacts.Language"/>.</summary>
    string? Language { get; }
}
