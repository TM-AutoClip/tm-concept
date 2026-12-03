using TMConcept.Core.Models;

namespace TMConcept.Core.Chat;

/// <summary>
/// The effort of the app's cheap, quick calls (topic suggestions, document topics, channel inspiration, the music prompt's translation): one
/// provider of the choice (review of music 2, 3 Dec 2026: it was the static <c>TopicSuggester.EffortFor</c> on a concrete class of another
/// area, called from four places; the code rules of 28 Nov and 1 Dec 2026 allow no static that decides). The user's own effort choice is not
/// used for these calls.
/// </summary>
public interface IChatEffortPolicy
{
    /// <summary>
    /// The effort sent with <paramref name="model"/> for a cheap call: <see cref="ChatEffortPolicy.Low"/> when the model has it, otherwise the
    /// lowest of its levels (a model with "minimal, medium, high" gets minimal, not the automatic high); empty for a model without effort levels.
    /// </summary>
    string Cheap(CatalogModel model);
}
