namespace TMConcept.Core.Channels;

/// <summary>The read side of <see cref="ChannelListing"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IChannelListing
{
    /// <summary>See <see cref="ChannelListing.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="ChannelListing.Description"/>.</summary>
    string Description { get; }

    /// <summary>See <see cref="ChannelListing.PhotoUrl"/>.</summary>
    string? PhotoUrl { get; }

    /// <summary>See <see cref="ChannelListing.Videos"/>.</summary>
    IReadOnlyList<ChannelVideo> Videos { get; }

    /// <summary>See <see cref="ChannelListing.Tabs"/>.</summary>
    IReadOnlyList<string> Tabs { get; }
}
