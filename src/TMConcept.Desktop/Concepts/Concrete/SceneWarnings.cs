using TMConcept.Core.Concepts;
using TMConcept.Core.Scenes;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The findings of the scene check (<see cref="ISceneFormat.Check"/>) in the user's language ("2 scenes, at least 4 needed; scene 1 has no
/// on-screen line"), for the yellow line of a concept and the question before approving it. Empty when the concept has none. A DI service
/// since S6 of the code layout report (it reads the script through the scene format).
/// </summary>
public sealed class SceneWarnings(ISceneFormat format, IAppText text, Core.Videos.IJobShape shape) : ISceneWarnings
{
    /// <inheritdoc />
    public IReadOnlyList<SceneProblem> Problems(string? content, IConcept concept, Core.Profiles.Profile? profile)
    {
        ArgumentNullException.ThrowIfNull(concept);
        return profile is null
            ? []
            : format.Check(content, concept.Language.Length > 0 ? concept.Language : profile.ContentLanguage,
                shape.SecondsOf(new Core.Videos.JobShapeSource(profile, concept)));
    }

    /// <inheritdoc />
    public string Text(IReadOnlyList<SceneProblem> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        return string.Join("; ", problems.Select(p => p.Kind switch
        {
            SceneProblemKind.TooFew => text.Format("concepts.scenes.few", p.Have, p.Need),
            SceneProblemKind.EmptyVisual => text.Format("concepts.scenes.empty", p.Scene),
            _ => text.Format("concepts.scenes.long", p.Scene, p.Have, p.Need),
        }));
    }

    /// <inheritdoc />
    public string Line(string? content, IConcept concept, Core.Profiles.Profile? profile)
    {
        if (profile is null)
        {
            return string.Empty;
        }

        var found = Text(Problems(content, concept, profile));
        return found.Length == 0 ? string.Empty : text.Format("concepts.scenes.warning", found);
    }
}
