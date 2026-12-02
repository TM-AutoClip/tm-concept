namespace TMConcept.Core.Channels;

/// <summary>The read side of <see cref="ChannelPrompt"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IChannelPrompt
{
    /// <summary>See <see cref="ChannelPrompt.System"/>.</summary>
    string System { get; }

    /// <summary>See <see cref="ChannelPrompt.User"/>.</summary>
    string User { get; }
}
