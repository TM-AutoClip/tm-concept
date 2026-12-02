namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="VideoRating"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoRating
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Profile.</summary>
    Guid ProfileId { get; }

    /// <summary>The concept the video was made from (null when it was deleted, or the video had none).</summary>
    Guid? ConceptId { get; }

    /// <summary>The video's folder relative to the library, without its version folder (v1, v2…): every version shares it.</summary>
    string VideoGroup { get; }

    /// <summary>Title copy.</summary>
    string Title { get; }

    /// <summary>Summary copy (the concept's two sentences; empty when the concept was already gone).</summary>
    string Summary { get; }

    /// <summary>Like or dislike.</summary>
    VideoVote Vote { get; }

    /// <summary>When it was rated (UTC).</summary>
    DateTimeOffset RatedAtUtc { get; }
}
