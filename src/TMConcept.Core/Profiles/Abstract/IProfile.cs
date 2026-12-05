namespace TMConcept.Core.Profiles;

/// <summary>The read side of <see cref="Profile"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IProfile
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Channel name.</summary>
    string Name { get; }

    /// <summary>Language of concepts and narration (<see cref="ContentLanguages"/>).</summary>
    string ContentLanguage { get; }

    /// <summary>The direction last chosen (plan 0.1.90): only the direction a new concept is written in; a job's is its concept's.</summary>
    VideoFormat Format { get; }

    /// <summary>Target length (seconds) of a vertical video of this channel (plan 0.1.90).</summary>
    int TargetSecondsVertical { get; }

    /// <summary>Target length (seconds) of a horizontal video of this channel (plan 0.1.90).</summary>
    int TargetSecondsHorizontal { get; }

    /// <summary>The channel's concept: vision, goal, what the videos are like, tone, what to avoid.</summary>
    string ConceptText { get; }

    /// <summary>
    /// The channel's content kind (0.1.72, <see cref="ContentKinds.ContentKindIds"/>: History, Science, Mystery…): each kind adds its own lines
    /// to the topic, concept, plan and image prompts and the voice instructions. Empty (every profile made before 0.1.72, and the default) =
    /// the model takes the kind from <see cref="ConceptText"/>; the app never picks a kind for the user.
    /// </summary>
    string ContentKind { get; }

    /// <summary>The template the fields were filled from (information only; the template never changes the profile later).</summary>
    string? TemplateId { get; }

    /// <summary>
    /// The channel photo (avatar): a copy in the library folder, relative to it like every library path (never a full path);
    /// <c>null</c> when none. The closing end card shows it as a circle next to the channel name. Backups carry its file and deleting the
    /// profile deletes it.
    /// </summary>
    string? ChannelPhoto { get; }

    /// <summary>Last concept number given in this profile (numbers are never reused, even after a permanent delete).</summary>
    int ConceptCounter { get; }

    /// <summary>Created (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }

    /// <summary>Last change (UTC).</summary>
    DateTimeOffset UpdatedAtUtc { get; }
}
