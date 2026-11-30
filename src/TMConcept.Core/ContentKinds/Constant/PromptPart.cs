namespace TMConcept.Core.ContentKinds;

/// <summary>
/// The prompts a content kind adds a part to (0.1.72, report "concept-konu-istem-yatay" §4): the topic suggestions, the concept prompts
/// (generated, documents, AI edit), the scene plan, the image prompts and the online voices' instructions.
/// </summary>
public enum PromptPart
{
    /// <summary>"Suggest topics": what a good topic of this kind is and which hooks fit it.</summary>
    Topics = 0,

    /// <summary>The concept prompts: the accuracy rule, the drawable elements and the hooks.</summary>
    Concept = 1,

    /// <summary>The scene plan of the app's drawer (English).</summary>
    Plan = 2,

    /// <summary>The image prompt step (English).</summary>
    Image = 3,

    /// <summary>The instructions of a voice that takes them (OpenAI, Gemini; English).</summary>
    Voice = 4,

    /// <summary>
    /// The look that often suits the kind (English), offered to the image prompt step only when the video has no illustration style
    /// (a style chosen per video): the image part says only what to show, so it never competes with a template's style.
    /// </summary>
    Look = 5,
}
