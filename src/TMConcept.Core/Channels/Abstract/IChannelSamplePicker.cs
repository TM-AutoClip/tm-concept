namespace TMConcept.Core.Channels;

/// <summary>
/// Picks the sample videos of a channel to measure (code layout 2: a service from DI, it decides; was a static class).
/// </summary>
public interface IChannelSamplePicker
{
    /// <summary>The asked number kept within the limits.</summary>
    int Clamp(int count);

    /// <summary>The samples of <paramref name="videos"/> (the channel's order: newest first).</summary>
    IReadOnlyList<ChannelVideo> Pick(IReadOnlyList<ChannelVideo> videos, int count);
}
