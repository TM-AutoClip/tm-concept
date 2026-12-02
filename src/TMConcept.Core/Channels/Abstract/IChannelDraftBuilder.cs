using TMConcept.Core.Profiles;

namespace TMConcept.Core.Channels;

/// <summary>
/// The numbers of a draft profile from a channel's videos (code layout 2: a service from DI, it decides; was a static class).
/// </summary>
public interface IChannelDraftBuilder
{
    /// <summary>
    /// The facts of <paramref name="listing"/>; the target length is kept within the limit of the format's frame from <paramref name="frames"/>
    /// (vertical when the format is not known, as the window then drafts a vertical profile).
    /// </summary>
    ChannelFacts Facts(ChannelListing listing, Frames.IFrameShapeCatalog frames);

    /// <summary>
    /// The target length of <paramref name="videos"/> (seconds), at most <paramref name="secondsMax"/> (the frame's limit), or null when no
    /// length is listed.
    /// </summary>
    int? TargetSeconds(IReadOnlyList<ChannelVideo> videos, int secondsMax);

    /// <summary>The format most of <paramref name="videos"/> have, or null when none tells (a tie is null too).</summary>
    VideoFormat? Format(IReadOnlyList<ChannelVideo> videos);

    /// <summary>The shape of one video, or null when it does not tell.</summary>
    VideoFormat? Shape(ChannelVideo video);
}
