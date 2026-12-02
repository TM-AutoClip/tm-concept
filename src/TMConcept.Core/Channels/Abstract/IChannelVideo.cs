namespace TMConcept.Core.Channels;

/// <summary>The read side of <see cref="ChannelVideo"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IChannelVideo
{
    /// <summary>See <see cref="ChannelVideo.Id"/>.</summary>
    string Id { get; }

    /// <summary>See <see cref="ChannelVideo.Url"/>.</summary>
    string Url { get; }

    /// <summary>See <see cref="ChannelVideo.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="ChannelVideo.Seconds"/>.</summary>
    double? Seconds { get; }

    /// <summary>See <see cref="ChannelVideo.Description"/>.</summary>
    string Description { get; }

    /// <summary>See <see cref="ChannelVideo.Uploaded"/>.</summary>
    DateOnly? Uploaded { get; }

    /// <summary>See <see cref="ChannelVideo.Width"/>.</summary>
    int Width { get; }

    /// <summary>See <see cref="ChannelVideo.Height"/>.</summary>
    int Height { get; }

    /// <summary>See <see cref="ChannelVideo.Live"/>.</summary>
    bool Live { get; }
}
