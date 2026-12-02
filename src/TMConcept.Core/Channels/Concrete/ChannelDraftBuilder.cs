using TMConcept.Core.Profiles;

namespace TMConcept.Core.Channels;

/// <summary>
/// The numbers of a draft profile from a channel's videos ("Kanaldan esinlen", 0.1.53): the target length is the median of the listed lengths,
/// rounded to 5 seconds and kept within <see cref="ProfileLimits.SecondsMin"/> and the longest length of the draft's frame
/// (<see cref="Frames.IFrameShape.SecondsMax"/>: review of release 4 — a channel of long videos whose format is not known or mostly vertical
/// gets the vertical draft the window shows, so its length stays a Short's, never a vertical 600 s the profile check refuses); the format is the shape
/// most of its videos have (taller than wide, a <c>/shorts/</c> address or a TikTok / Instagram video = vertical; wider than tall = horizontal);
/// the language is <see cref="ChannelLanguageGuess"/> of its titles. Each is null when the videos do not tell. Pure.
/// </summary>
public sealed class ChannelDraftBuilder(IChannelLanguageGuess languages, ITempoProfileMerger merger) : IChannelDraftBuilder
{
    private static readonly string[] VerticalHosts = ["tiktok.com", "instagram.com"];

    /// <summary>
    /// The facts of <paramref name="listing"/>; the target length is kept within the limit of the format's frame from <paramref name="frames"/>
    /// (vertical when the format is not known, as the window then drafts a vertical profile).
    /// </summary>
    public ChannelFacts Facts(ChannelListing listing, Frames.IFrameShapeCatalog frames)
    {
        ArgumentNullException.ThrowIfNull(listing);
        ArgumentNullException.ThrowIfNull(frames);
        var format = Format(listing.Videos);
        var limit = frames.Of(format ?? VideoFormat.Vertical).SecondsMax;
        return new ChannelFacts(TargetSeconds(listing.Videos, limit), format, languages.Guess(listing.Videos.Select(v => v.Title)));
    }

    /// <summary>
    /// The target length of <paramref name="videos"/> (seconds), at most <paramref name="secondsMax"/> (the frame's limit), or null when no
    /// length is listed.
    /// </summary>
    public int? TargetSeconds(IReadOnlyList<ChannelVideo> videos, int secondsMax)
    {
        ArgumentNullException.ThrowIfNull(videos);
        var lengths = videos.Where(v => !v.Live && v.Seconds is > 0).Select(v => v.Seconds!.Value).ToList();
        if (lengths.Count == 0)
        {
            return null;
        }

        var median = merger.Median(lengths);
        var rounded = (int)(Math.Round(median / 5, MidpointRounding.AwayFromZero) * 5);
        return Math.Clamp(rounded, ProfileLimits.SecondsMin, Math.Max(ProfileLimits.SecondsMin, secondsMax));
    }

    /// <summary>The format most of <paramref name="videos"/> have, or null when none tells (a tie is null too).</summary>
    public VideoFormat? Format(IReadOnlyList<ChannelVideo> videos)
    {
        ArgumentNullException.ThrowIfNull(videos);

        // Counted per format, not with a switch on each one (§36, 0.1.75): a new format is counted without a new case.
        var counts = videos.Select(Shape).OfType<VideoFormat>().GroupBy(f => f).Select(g => (Format: g.Key, Count: g.Count()))
            .OrderByDescending(c => c.Count).ToList();
        if (counts.Count == 0 || (counts.Count > 1 && counts[0].Count == counts[1].Count))
        {
            return null;
        }

        return counts[0].Format;
    }

    /// <summary>The shape of one video, or null when it does not tell.</summary>
    public VideoFormat? Shape(ChannelVideo video)
    {
        ArgumentNullException.ThrowIfNull(video);
        if (video.Width > 0 && video.Height > 0 && video.Width != video.Height)
        {
            return video.Height > video.Width ? VideoFormat.Vertical : VideoFormat.Horizontal;
        }

        if (!Uri.TryCreate(video.Url, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var host = uri.Host.ToLowerInvariant();
        return uri.AbsolutePath.Contains("/shorts/", StringComparison.OrdinalIgnoreCase)
            || VerticalHosts.Any(h => host == h || host.EndsWith("." + h, StringComparison.Ordinal))
            ? VideoFormat.Vertical
            : null;
    }
}
