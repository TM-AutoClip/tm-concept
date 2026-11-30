namespace TMConcept.Core.ContentKinds;

/// <summary>
/// A channel's content kind (0.1.72, report "concept-konu-istem-yatay" §4, the developer's decision 6 of 29 Nov 2026): History, Science,
/// Mystery… Each kind adds its own part to the topic, concept, plan and image prompts and the voice instructions (an accuracy rule, the
/// elements that draw well, the hooks that fit, topic examples). Until 0.1.71 those lines were written for history in every prompt and pulled
/// other channels towards it. A new kind is a new class and its fragment files, registered in DI; nothing branches on the kind.
/// </summary>
public interface IContentKind
{
    /// <summary>The stored id (<see cref="ContentKindIds"/>; empty = taken from the channel content).</summary>
    string Id { get; }

    /// <summary>
    /// The kind's key in the screen's words (<c>profile.kind.&lt;key&gt;</c>) and in a concept's prompt version: the id, "auto" for the kind
    /// taken from the channel content (review of 0.1.72: the key is the kind's own, nothing branches on an empty id).
    /// </summary>
    string LabelKey { get; }

    /// <summary>Where the kind stands in the profile's list (lower first).</summary>
    int Order { get; }

    /// <summary>
    /// The kind's lines for <paramref name="part"/> in <paramref name="language"/> (a prompt language: "tr" or "en"; the plan, image and voice
    /// parts are always English), one per line; empty when the kind says nothing there.
    /// </summary>
    string Fragment(PromptPart part, string language);
}
