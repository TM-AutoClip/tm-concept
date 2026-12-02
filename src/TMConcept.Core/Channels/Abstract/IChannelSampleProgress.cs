using TMConcept.Core.References;

namespace TMConcept.Core.Channels;

/// <summary>
/// Reports a sample video's measure progress (download, measure) as the channel look's own progress: the sample's number with the
/// measure's share of it (code layout: the inspirer's progress bridge is bound to a contract of ours).
/// </summary>
public interface IChannelSampleProgress : IProgress<ReferenceProgress>
{
    /// <summary>The sample this bridge reports for (0-based).</summary>
    int Index { get; }
}
