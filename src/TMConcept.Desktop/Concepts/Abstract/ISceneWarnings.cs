using TMConcept.Core.Concepts;

namespace TMConcept.Desktop.Concepts;

/// <summary>
/// The scene check of a concept (<see cref="Core.Scenes.ISceneFormat.Check"/>) for the open profile, in the user's language ("2 scenes, at
/// least 4 needed; scene 1 has no on-screen line"): for the yellow line of a concept and the question before approving it.
/// </summary>
public interface ISceneWarnings
{
    /// <summary>
    /// The findings of <paramref name="content"/> (the text of <paramref name="concept"/>, perhaps edited) for the concept's own target length
    /// (plan 0.1.90: a concept keeps the direction and length it was written in, read through <see cref="Core.Videos.IJobShape"/> with the
    /// concept, never the profile's last chosen direction), in the concept's language (empty = the profile's); none when no profile is open.
    /// </summary>
    IReadOnlyList<SceneProblem> Problems(string? content, IConcept concept, Core.Profiles.Profile? profile);

    /// <summary>The findings joined; empty = none.</summary>
    string Text(IReadOnlyList<SceneProblem> problems);

    /// <summary>
    /// The yellow line of <paramref name="concept"/> whose scenes (<paramref name="content"/>) fail the check of
    /// <see cref="Problems"/> (empty when they pass or no profile is open).
    /// </summary>
    string Line(string? content, IConcept concept, Core.Profiles.Profile? profile);
}
