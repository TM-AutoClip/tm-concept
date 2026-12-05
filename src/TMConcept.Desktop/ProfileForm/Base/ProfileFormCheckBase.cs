using TMConcept.Core.Profiles;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.ProfileForm;

/// <summary>
/// The form's rule (<see cref="IProfileFormCheck"/>), checked in the order of the form (name, language, length, content); a subclass says
/// each problem in the interface language.
/// </summary>
public abstract class ProfileFormCheckBase : IProfileFormCheck
{
    /// <inheritdoc />
    public string? Problem(string name, ChoiceOption? language, decimal? targetSeconds, int secondsMax, string conceptText) =>
        NameOrLanguage(name, language)
        ?? (Outside(targetSeconds, secondsMax) ? SecondsProblem(secondsMax) : null)
        ?? Content(conceptText);

    /// <inheritdoc />
    public string? Problem(string name, ChoiceOption? language, IReadOnlyList<(Core.Frames.IFrameShape Shape, decimal? Seconds)> lengths, string conceptText)
    {
        ArgumentNullException.ThrowIfNull(lengths);
        return NameOrLanguage(name, language)
            ?? lengths.Where(l => Outside(l.Seconds, l.Shape.SecondsMax)).Select(l => ShapeSecondsProblem(l.Shape)).FirstOrDefault()
            ?? Content(conceptText);
    }

    private string? NameOrLanguage(string name, ChoiceOption? language)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Trim().Length == 0 || name.Trim().Length > ProfileLimits.NameMax)
        {
            return NameProblem();
        }

        return language is null ? LanguageProblem() : null;
    }

    private static bool Outside(decimal? seconds, int secondsMax) => seconds is null || seconds < ProfileLimits.SecondsMin || seconds > secondsMax;

    private string? Content(string conceptText)
    {
        ArgumentNullException.ThrowIfNull(conceptText);
        return conceptText.Trim().Length == 0 || conceptText.Length > ProfileLimits.ConceptTextMax ? ContentProblem() : null;
    }

    /// <summary>The name is empty or too long.</summary>
    protected abstract string NameProblem();

    /// <summary>No language is chosen.</summary>
    protected abstract string LanguageProblem();

    /// <summary>The target length is outside <see cref="ProfileLimits.SecondsMin"/>–<paramref name="secondsMax"/>.</summary>
    protected abstract string SecondsProblem(int secondsMax);

    /// <summary>
    /// <paramref name="shape"/>'s target length is outside <see cref="ProfileLimits.SecondsMin"/>–<see cref="Core.Frames.IFrameShape.SecondsMax"/>;
    /// the message names the shape (plan 0.1.90 review).
    /// </summary>
    protected abstract string ShapeSecondsProblem(Core.Frames.IFrameShape shape);

    /// <summary>The channel content is empty or too long.</summary>
    protected abstract string ContentProblem();
}
