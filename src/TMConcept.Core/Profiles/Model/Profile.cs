namespace TMConcept.Core.Profiles;

/// <summary>
/// A profile = a channel: what kind of videos it makes, in which language and format. Its models (voice, images, engine…) are step
/// choices kept next to it (<see cref="Models.IStepModelStore"/>): the last models used on each page.
/// </summary>
public sealed class Profile : IProfile
{
    /// <summary>Id.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Channel name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Language of concepts and narration (<see cref="ContentLanguages"/>).</summary>
    public string ContentLanguage { get; set; } = ContentLanguages.English;

    /// <summary>
    /// The direction last chosen (plan 0.1.90): only the direction a new concept is written in. A job's direction is its concept's own
    /// (<see cref="Concepts.IConcept.Format"/>), read through <see cref="Videos.IJobShape"/>.
    /// </summary>
    public VideoFormat Format { get; set; } = VideoFormat.Vertical;

    /// <summary>
    /// Target length (seconds) of a vertical video of this channel (plan 0.1.90: a profile carries both directions; at most the tall shape's
    /// <see cref="Frames.IFrameShape.SecondsMax"/>). Read and written through the shape (<see cref="Frames.IFrameShape.SecondsOf"/>).
    /// </summary>
    public int TargetSecondsVertical { get; set; } = ProfileLimits.VerticalSecondsStandard;

    /// <summary>
    /// Target length (seconds) of a horizontal video of this channel (plan 0.1.90; at most the wide shape's
    /// <see cref="Frames.IFrameShape.SecondsMax"/>). Read and written through the shape (<see cref="Frames.IFrameShape.SecondsOf"/>).
    /// </summary>
    public int TargetSecondsHorizontal { get; set; } = ProfileLimits.HorizontalSecondsStandard;

    /// <summary>The channel's concept: vision, goal, what the videos are like, tone, what to avoid.</summary>
    public string ConceptText { get; set; } = string.Empty;

    /// <summary>
    /// The channel's content kind (0.1.72, <see cref="ContentKinds.ContentKindIds"/>: History, Science, Mystery…): each kind adds its own lines
    /// to the topic, concept, plan and image prompts and the voice instructions. Empty (every profile made before 0.1.72, and the default) =
    /// the model takes the kind from <see cref="ConceptText"/>; the app never picks a kind for the user.
    /// </summary>
    public string ContentKind { get; set; } = string.Empty;

    /// <summary>The template the fields were filled from (information only; the template never changes the profile later).</summary>
    public string? TemplateId { get; set; }

    /// <summary>
    /// The channel photo (avatar): a copy in the library folder, relative to it like every library path (never a full path);
    /// <c>null</c> when none. The closing end card shows it as a circle next to the channel name. Backups carry its file and deleting the
    /// profile deletes it.
    /// </summary>
    public string? ChannelPhoto { get; set; }

    /// <summary>Last concept number given in this profile (numbers are never reused, even after a permanent delete).</summary>
    public int ConceptCounter { get; set; }

    /// <summary>Created (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Last change (UTC).</summary>
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
