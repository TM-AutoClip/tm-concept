using TMConcept.Core.Render;

namespace TMConcept.Core.Videos;

/// <summary>
/// The video's language: the visuals and captions are in it, and a word the model writes into the code itself (a label, a year's caption)
/// must be in it too, never in English by habit.
/// </summary>
public sealed class CodeUserLanguageSection : VideoCodeUserSectionBase
{
    /// <inheritdoc />
    public override int Order => 30;

    /// <inheritdoc />
    protected override string Write(RenderInput input, string frame)
    {
        var language = Profiles.OutputLanguages.Of(input.Language);
        return string.Create(C, $"Video language: {language.English} ({language.Code}). Any word you write into the code yourself is in {language.English}.\n");
    }
}
