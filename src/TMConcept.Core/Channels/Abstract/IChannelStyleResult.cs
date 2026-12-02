namespace TMConcept.Core.Channels;

/// <summary>The read side of <see cref="ChannelStyleResult"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IChannelStyleResult
{
    /// <summary>See <see cref="ChannelStyleResult.ConceptText"/>.</summary>
    string ConceptText { get; }

    /// <summary>See <see cref="ChannelStyleResult.CostUsd"/>.</summary>
    decimal CostUsd { get; }

    /// <summary>See <see cref="ChannelStyleResult.Exact"/>.</summary>
    bool Exact { get; }
}
