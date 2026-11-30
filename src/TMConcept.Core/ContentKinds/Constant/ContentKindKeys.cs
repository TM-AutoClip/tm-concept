namespace TMConcept.Core.ContentKinds;

/// <summary>
/// Which lines of a kind's fragment file go into which prompt (the file's <c>@key=</c> lines, in this order). One table, so the part a prompt
/// gets is data, not a branch: a new prompt part is a new row, a new kind only new files.
/// </summary>
public static class ContentKindKeys
{
    /// <summary>The fragment keys of every part.</summary>
    public static readonly IReadOnlyDictionary<PromptPart, IReadOnlyList<string>> Parts = new Dictionary<PromptPart, IReadOnlyList<string>>
    {
        [PromptPart.Topics] = ["examples", "hooks"],
        [PromptPart.Concept] = ["accuracy", "drawable", "hooks"],
        [PromptPart.Plan] = ["plan"],
        [PromptPart.Image] = ["image"],
        [PromptPart.Voice] = ["voice"],
        [PromptPart.Look] = ["look"],
    };

    /// <summary>The parts written only in English (the plan, image, look and voice prompts are English whatever the video's language).</summary>
    public static readonly IReadOnlyList<PromptPart> EnglishOnly = [PromptPart.Plan, PromptPart.Image, PromptPart.Voice, PromptPart.Look];
}
