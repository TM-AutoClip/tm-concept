namespace TMConcept.Core.Interest;

/// <summary>
/// Every number of the weighted interest in one place (release 3, the developer's decision 1 of 29 Nov 2026: "concept generated &lt; video
/// produced &lt; 👍, 👎 negative; Claude sets the weights and the exploration share"). The signals add up per concept, so a liked video counts
/// written + produced + liked = 1 + 3 + 6 = 10, a made but unrated one 4, a concept that never became a video 1, a disliked video 1 + 3 - 6 =
/// -2 and a concept trashed for its topic 1 - 3 = -2. "Written" is the user's pick, not the model's output: the concepts of one topic share
/// one written point (three siblings of a picked topic are one pick), and the topicless concepts of one idea, documents or research run
/// share at most <see cref="RunWrittenMax"/> (a run of 100 concepts the model made up, none of them looked at yet, must not outweigh a liked
/// video). Read only through <see cref="IInterestSettingsProvider"/>.
/// </summary>
public sealed record InterestSettings : IInterestSettings
{
    /// <summary>A concept was written for the topic (the user picked it or asked for it): the weakest sign of interest.</summary>
    public double ConceptWritten { get; init; } = 1;

    /// <summary>
    /// Most "concept written" points the topicless concepts of one run (an idea, documents or research run) give together: each counts
    /// <c>min(1, RunWrittenMax / concepts of the run)</c>. 3: a whole run weighs at most a made video, never a liked one.
    /// </summary>
    public double RunWrittenMax { get; init; } = 3;

    /// <summary>A video was made of it: the user spent the production on it (three times a written concept).</summary>
    public double VideoProduced { get; init; } = 3;

    /// <summary>👍 on its video: the approval (no separate approve button, the developer's decision 2), the strongest sign.</summary>
    public double VideoLiked { get; init; } = 6;

    /// <summary>👎 on its video: outweighs having made it, so the topic ends below zero.</summary>
    public double VideoDisliked { get; init; } = -6;

    /// <summary>Trashed for its topic: outweighs having written it.</summary>
    public double TopicTrashed { get; init; } = -3;

    /// <summary>👍 on a video counts once for the concept type it was told as.</summary>
    public double StyleLiked { get; init; } = 1;

    /// <summary>👎 on a video counts once against its concept type (a dislike may be the topic too, so the style takes only one point).</summary>
    public double StyleDisliked { get; init; } = -1;

    /// <summary>Trashed for its telling: once against its concept type.</summary>
    public double TellingTrashed { get; init; } = -1;

    /// <summary>
    /// A signal loses half its weight after this many days, so the channel's recent taste leads (120 days: about a season of uploads; a
    /// year-old like still counts an eighth).
    /// </summary>
    public double HalfLifeDays { get; init; } = 120;

    /// <summary>
    /// Share of the topics left to new directions inside the channel's scope (30 %): the interest steers the other 70 % in proportion to the
    /// themes' shares and never filters the rest out, so a channel does not shrink to its first hits.
    /// </summary>
    public int ExplorePercent { get; init; } = 30;

    /// <summary>Most liked themes sent (more would read as a list of subjects to copy).</summary>
    public int MaxThemes { get; init; } = 6;

    /// <summary>Most low-interest themes sent.</summary>
    public int MaxLowThemes { get; init; } = 3;

    /// <summary>A liked theme under this share of the listed ones is left out (noise).</summary>
    public int MinThemePercent { get; init; } = 5;

    /// <summary>
    /// The interest block is sent only from this many concepts and videos with a positive score on: with one or two the "themes" would only be
    /// their titles again.
    /// </summary>
    public int MinItems { get; init; } = 3;

    /// <summary>A word shared by more than this percent of the scored titles names no theme (on a one-subject channel it is the subject).</summary>
    public int ThemeShareMax { get; init; } = 40;

    /// <summary>The share rule of <see cref="ThemeShareMax"/> applies from this many scored titles on.</summary>
    public int ThemeShareMinItems { get; init; } = 10;
}
