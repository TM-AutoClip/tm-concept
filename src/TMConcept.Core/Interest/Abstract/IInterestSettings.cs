namespace TMConcept.Core.Interest;

/// <summary>The read side of <see cref="InterestSettings"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IInterestSettings
{
    /// <summary>A concept was written for the topic (the user picked it or asked for it): the weakest sign of interest.</summary>
    double ConceptWritten { get; }

    /// <summary>
    /// Most "concept written" points the topicless concepts of one run (an idea, documents or research run) give together: each counts
    /// <c>min(1, RunWrittenMax / concepts of the run)</c>. 3: a whole run weighs at most a made video, never a liked one.
    /// </summary>
    double RunWrittenMax { get; }

    /// <summary>A video was made of it: the user spent the production on it (three times a written concept).</summary>
    double VideoProduced { get; }

    /// <summary>👍 on its video: the approval (no separate approve button, the developer's decision 2), the strongest sign.</summary>
    double VideoLiked { get; }

    /// <summary>👎 on its video: outweighs having made it, so the topic ends below zero.</summary>
    double VideoDisliked { get; }

    /// <summary>Trashed for its topic: outweighs having written it.</summary>
    double TopicTrashed { get; }

    /// <summary>👍 on a video counts once for the concept type it was told as.</summary>
    double StyleLiked { get; }

    /// <summary>👎 on a video counts once against its concept type (a dislike may be the topic too, so the style takes only one point).</summary>
    double StyleDisliked { get; }

    /// <summary>Trashed for its telling: once against its concept type.</summary>
    double TellingTrashed { get; }

    /// <summary>
    /// A signal loses half its weight after this many days, so the channel's recent taste leads (120 days: about a season of uploads; a
    /// year-old like still counts an eighth).
    /// </summary>
    double HalfLifeDays { get; }

    /// <summary>
    /// Share of the topics left to new directions inside the channel's scope (30 %): the interest steers the other 70 % in proportion to the
    /// themes' shares and never filters the rest out, so a channel does not shrink to its first hits.
    /// </summary>
    int ExplorePercent { get; }

    /// <summary>Most liked themes sent (more would read as a list of subjects to copy).</summary>
    int MaxThemes { get; }

    /// <summary>Most low-interest themes sent.</summary>
    int MaxLowThemes { get; }

    /// <summary>A liked theme under this share of the listed ones is left out (noise).</summary>
    int MinThemePercent { get; }

    /// <summary>
    /// The interest block is sent only from this many concepts and videos with a positive score on: with one or two the "themes" would only be
    /// their titles again.
    /// </summary>
    int MinItems { get; }

    /// <summary>A word shared by more than this percent of the scored titles names no theme (on a one-subject channel it is the subject).</summary>
    int ThemeShareMax { get; }

    /// <summary>The share rule of <see cref="ThemeShareMax"/> applies from this many scored titles on.</summary>
    int ThemeShareMinItems { get; }
}
