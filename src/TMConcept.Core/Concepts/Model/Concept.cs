namespace TMConcept.Core.Concepts;

/// <summary>A video concept: title, two-sentence summary and the voice-over script with <c>[on screen: …]</c> scene lines.</summary>
public sealed class Concept : IConcept
{
    /// <summary>Id.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Profile (channel).</summary>
    public Guid ProfileId { get; set; }

    /// <summary>Number inside the profile (increasing, never reused).</summary>
    public int Number { get; set; }

    /// <summary>Status.</summary>
    public ConceptStatus Status { get; set; } = ConceptStatus.New;

    /// <summary>Title.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Two-sentence summary (from the model).</summary>
    public string Summary { get; set; } = string.Empty;

    /// <summary>Voice-over script; scene lines in square brackets.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// The direction it was written in (plan 0.1.90: the direction is the job's, not the channel's); its video is made in it. Concepts made
    /// before 0.1.90 got their profile's direction.
    /// </summary>
    public Profiles.VideoFormat Format { get; set; }

    /// <summary>
    /// Its target length in seconds (plan 0.1.90), the profile's length of its direction when it was written; 0 = none of its own (its
    /// profile's length of its direction is used).
    /// </summary>
    public int TargetSeconds { get; set; }

    /// <summary>Content language.</summary>
    public string Language { get; set; } = string.Empty;

    /// <summary>The generation run that produced it.</summary>
    public Guid? RunId { get; set; }

    /// <summary>The most similar earlier concept (when the duplicate check found one).</summary>
    public Guid? SimilarToId { get; set; }

    /// <summary>Similarity to <see cref="SimilarToId"/> (0..1).</summary>
    public double? Similarity { get; set; }

    /// <summary>Short note of the duplicate check ("similar to #212 (71 %)").</summary>
    public string DuplicateNote { get; set; } = string.Empty;

    /// <summary>The documents a concept made from documents is based on, by title ("Byzantine trade; The Nika riots"); empty otherwise.</summary>
    public string Sources { get; set; } = string.Empty;

    /// <summary>
    /// The version of the prompt that wrote it (0.1.72, report "concept-konu-istem-yatay" §4: "concepts@2/history/full" = the prompt file and
    /// its <c>@version</c>, the profile's content kind, the prompt mode): a vote on its video is a vote on that prompt version. Empty for a
    /// concept written by hand or before 0.1.72.
    /// </summary>
    public string PromptVersion { get; set; } = string.Empty;

    /// <summary>
    /// The suggested topic it was written for (release 3, report "concept-konu-istem-yatay" §1: the model may change the title, so the topic
    /// memory cannot rely on the title alone): a topic whose concept got a video is never suggested again, one whose concepts got none may come
    /// back. A documents run of topics found in the documents ("Konu bul") keeps the found topic too. Empty for a concept of an idea run, a
    /// documents run without topics, a research run, a hand-written one, or one made before release 3.
    /// </summary>
    public string Topic { get; set; } = string.Empty;

    /// <summary>
    /// The concept type it was written as (<see cref="ConceptTypes.ConceptTypeIds"/>: story, list, mystery…; the user's choice or the one the
    /// model picked), so a vote on its video counts for that telling (<see cref="Interest.IInterestReader"/>). Empty when unknown.
    /// </summary>
    public string ConceptType { get; set; } = string.Empty;

    /// <summary>Created (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>When it was approved or rejected (UTC).</summary>
    public DateTimeOffset? DecidedAtUtc { get; set; }

    /// <summary>Why it is in the trash (<see cref="TrashReason.None"/> when it is not, or no reason was given).</summary>
    public TrashReason TrashReason { get; set; }
}
