namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="Concept"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConcept
{
    /// <summary>Id.</summary>
    Guid Id { get; }

    /// <summary>Profile (channel).</summary>
    Guid ProfileId { get; }

    /// <summary>Number inside the profile (increasing, never reused).</summary>
    int Number { get; }

    /// <summary>Status.</summary>
    ConceptStatus Status { get; }

    /// <summary>Title.</summary>
    string Title { get; }

    /// <summary>Two-sentence summary (from the model).</summary>
    string Summary { get; }

    /// <summary>Voice-over script; scene lines in square brackets.</summary>
    string Content { get; }

    /// <summary>
    /// The direction it was written in (plan 0.1.90: the direction is the job's, not the channel's); its video is made in it. Concepts made
    /// before 0.1.90 got their profile's direction.
    /// </summary>
    Profiles.VideoFormat Format { get; }

    /// <summary>
    /// Its target length in seconds (plan 0.1.90), the profile's length of its direction when it was written; 0 = none of its own (its
    /// profile's length of its direction is used).
    /// </summary>
    int TargetSeconds { get; }

    /// <summary>Content language.</summary>
    string Language { get; }

    /// <summary>The generation run that produced it.</summary>
    Guid? RunId { get; }

    /// <summary>The most similar earlier concept (when the duplicate check found one).</summary>
    Guid? SimilarToId { get; }

    /// <summary>Similarity to <see cref="SimilarToId"/> (0..1).</summary>
    double? Similarity { get; }

    /// <summary>Short note of the duplicate check ("similar to #212 (71 %)").</summary>
    string DuplicateNote { get; }

    /// <summary>The documents a concept made from documents is based on, by title ("Byzantine trade; The Nika riots"); empty otherwise.</summary>
    string Sources { get; }

    /// <summary>The version of the prompt that wrote it (0.1.72, report "concept-konu-istem-yatay" §4: "concepts@2/history/full" = the prompt file and its <c>@version</c>, the profile's content kind, the prompt mode): a vote on its video is a vote on that prompt version. Empty for a concept written by hand or before 0.1.72.</summary>
    string PromptVersion { get; }

    /// <summary>The suggested topic it was written for (release 3, report "concept-konu-istem-yatay" §1: the model may change the title, so the topic memory cannot rely on the title alone): a topic whose concept got a video is never suggested again, one whose concepts got none may come back. A documents run of topics found in the documents ("Konu bul") keeps the found topic too. Empty for a concept of an idea run, a documents run without topics, a research run, a hand-written one, or one made before release 3.</summary>
    string Topic { get; }

    /// <summary>The concept type it was written as (<see cref="ConceptTypes.ConceptTypeIds"/>: story, list, mystery…; the user's choice or the one the model picked), so a vote on its video counts for that telling (<see cref="Interest.IInterestReader"/>). Empty when unknown.</summary>
    string ConceptType { get; }

    /// <summary>Created (UTC).</summary>
    DateTimeOffset CreatedAtUtc { get; }

    /// <summary>When it was approved or rejected (UTC).</summary>
    DateTimeOffset? DecidedAtUtc { get; }

    /// <summary>Why it is in the trash (<see cref="TrashReason.None"/> when it is not, or no reason was given).</summary>
    TrashReason TrashReason { get; }
}
