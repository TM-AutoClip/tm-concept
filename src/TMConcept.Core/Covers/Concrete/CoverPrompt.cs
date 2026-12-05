using System.Text;

namespace TMConcept.Core.Covers;

/// <summary>
/// <see cref="ICoverPrompt"/> (plan 0.1.93): the cover's instructions (a hook of at most <see cref="CoverWriterBase.HookWordsMax"/> words in
/// the video's language, an English picture prompt ending with <see cref="CoverWriterBase.NoText"/>, the two bands), the video's title, topic,
/// picture shape and the start of its narration (<see cref="NarrationMax"/>), and four short fields as the answer.
/// </summary>
public sealed class CoverPrompt : ICoverPrompt
{
    /// <summary>The most characters of the narration sent with the prompt (the start of a long video says what it is about).</summary>
    public const int NarrationMax = 4000;

    /// <summary>The answer's output limit (four short fields).</summary>
    public const int OutputLimit = 800;

    /// <summary>The stable part of the prompt.</summary>
    public const string Instructions =
        "You design the cover (thumbnail) of a video. The program draws the cover in two layers: an image model paints the picture from your "
        + "prompt, then the program writes your hook over it in large letters. Answer with JSON only.\n"
        + "- hook: at most 4 words in the video's language, a short teaser that makes people click; it must not repeat the title, it adds to it. "
        + "Write it with the language's own letters (Turkish: ç ğ ı İ ö ş ü).\n"
        + "- image_prompt: in English, one picture with one clear subject, strong contrast and few details, and an empty, calm area where the "
        + "hook will go; it must end with \"no text\" (the picture must show no letters, signs or logos).\n"
        + "- layout: the band the hook goes in: top, center or bottom.\n"
        + "- risk_zone: the band the picture's subject sits in, which the hook must not cover: top, center or bottom, never the same as layout.";

    /// <inheritdoc />
    public string System => Instructions;

    /// <inheritdoc />
    public int OutputTokens => OutputLimit;

    /// <inheritdoc />
    public string User(CoverBrief brief, IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(brief);
        ArgumentNullException.ThrowIfNull(problems);
        var narration = brief.Narration.Length > NarrationMax ? brief.Narration[..NarrationMax] : brief.Narration;
        var user = new StringBuilder()
            .Append("Video language: ").AppendLine(brief.Language)
            .Append("Title: ").AppendLine(brief.Title)
            .Append("Topic: ").AppendLine(brief.Topic.Length > 0 ? brief.Topic : brief.Title)
            .Append("Picture: ").AppendLine(brief.Frame)
            .AppendLine("Narration:")
            .AppendLine(narration);
        if (problems.Count > 0)
        {
            user.AppendLine().AppendLine("Your last answer had these problems; answer again without them:");
            foreach (var problem in problems)
            {
                user.Append("- ").AppendLine(problem);
            }
        }

        return user.ToString();
    }
}
