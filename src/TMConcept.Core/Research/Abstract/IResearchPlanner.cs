using TMConcept.Core.Text;

namespace TMConcept.Core.Research;

/// <summary>The contract of <see cref="ResearchPlanner"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IResearchPlanner
{
    /// <summary>The plan of <paramref name="request"/> over <paramref name="backends"/>.</summary>
    ResearchPlan Plan(ResearchRequest request, IReadOnlyList<IResearchBackend> backends);

    /// <summary>
    /// The languages read for <paramref name="subject"/> of a profile in <paramref name="language"/>: that language, English, the user's
    /// <paramref name="extra"/> ones, then the subject's (<see cref="ResearchLanguageHints"/>, in the table's order), each once, at most
    /// <see cref="ResearchLimits.LanguagesMax"/>.
    /// </summary>
    IReadOnlyList<string> Languages(string subject, string language, IReadOnlyList<string> extra);

    /// <summary>
    /// The languages a hit found in <paramref name="language"/> is wanted in as well: the more preferred read languages (an English article's
    /// Turkish version is read instead of it) and the ones not searched directly (its Greek version is a source of its own). A searched
    /// language that is less preferred is left out: the run never reads a Turkish hit's English version.
    /// </summary>
    IReadOnlyList<string> LinkLanguages(IReadOnlyList<string> languages, int searched, string language);

    /// <summary>The languages the words of <paramref name="subject"/> point at, in the table's order.</summary>
    IReadOnlyList<string> Hinted(string subject);
}
