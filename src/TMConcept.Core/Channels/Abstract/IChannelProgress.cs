namespace TMConcept.Core.Channels;

/// <summary>The read side of <see cref="ChannelProgress"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IChannelProgress
{
    /// <summary>See <see cref="ChannelProgress.Stage"/>.</summary>
    string Stage { get; }

    /// <summary>See <see cref="ChannelProgress.Index"/>.</summary>
    int Index { get; }

    /// <summary>See <see cref="ChannelProgress.Count"/>.</summary>
    int Count { get; }

    /// <summary>See <see cref="ChannelProgress.Fraction"/>.</summary>
    double Fraction { get; }
}
