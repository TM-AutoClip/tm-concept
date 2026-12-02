using System.Globalization;
using System.Text;
using TMConcept.Core.Duplicates;
using TMConcept.Core.Profiles;
using TMConcept.Core.Text;
using TMConcept.Core.Videos;

namespace TMConcept.Core.Concepts;

/// <summary>
/// Writes a profile's past for the prompts, locally (code layout 2: a service from DI, it decides which lines; was a static class).
/// </summary>
public interface IPromptMemoryBuilder
{
    /// <summary>
    /// Builds the memory of <paramref name="concepts"/> (any order; the content is needed only for the telling dislikes) and
    /// <paramref name="wishes"/> (newest first) and <paramref name="ratings"/> (any order); the words of <paramref name="channelContent"/> name no
    /// theme. <paramref name="history"/>: the concepts sorted by <see cref="ITopicHistorySource"/> (the one place that decides which topic
    /// is done; nothing is sorted here).
    /// </summary>
    PromptMemory Build(IReadOnlyList<Concept> concepts, IReadOnlyList<string> wishes, string contentLanguage, TopicHistory history, string? channelContent = null, IReadOnlyList<VideoRating>? ratings = null);

    /// <summary>
    /// The older titles (newest first) in at most <paramref name="maxLines"/> lines (default <see cref="PromptMemoryLimits.CoveredThemeLines"/>): series, themes with counts,
    /// then single titles. A word of <paramref name="channelContent"/> or one shared by more than
    /// <see cref="PromptMemoryLimits.ThemeShareMax"/> percent of the titles names no theme: on a single-subject channel it would take in
    /// nearly every title and tell the model nothing.
    /// </summary>
    List<string> Condense(IReadOnlyList<string> olderNewestFirst, OutputLanguage language, string? channelContent = null, int maxLines = PromptMemoryLimits.CoveredThemeLines);
}
