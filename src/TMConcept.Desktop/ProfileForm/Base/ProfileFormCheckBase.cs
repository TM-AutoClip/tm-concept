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
    public string? Problem(string name, ChoiceOption? language, decimal? targetSeconds, int secondsMax, string conceptText)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(conceptText);
        if (name.Trim().Length == 0 || name.Trim().Length > ProfileLimits.NameMax)
        {
            return NameProblem();
        }

        if (language is null)
        {
            return LanguageProblem();
        }

        if (targetSeconds is null || targetSeconds < ProfileLimits.SecondsMin || targetSeconds > secondsMax)
        {
            return SecondsProblem(secondsMax);
        }

        return conceptText.Trim().Length == 0 || conceptText.Length > ProfileLimits.ConceptTextMax ? ContentProblem() : null;
    }

    /// <summary>The name is empty or too long.</summary>
    protected abstract string NameProblem();

    /// <summary>No language is chosen.</summary>
    protected abstract string LanguageProblem();

    /// <summary>The target length is outside <see cref="ProfileLimits.SecondsMin"/>–<paramref name="secondsMax"/>.</summary>
    protected abstract string SecondsProblem(int secondsMax);

    /// <summary>The channel content is empty or too long.</summary>
    protected abstract string ContentProblem();
}
