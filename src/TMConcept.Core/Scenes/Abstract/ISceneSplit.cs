namespace TMConcept.Core.Scenes;

/// <summary>The read side of <see cref="SceneSplit"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ISceneSplit
{
    /// <summary>See <see cref="SceneSplit.Scenes"/>.</summary>
    IReadOnlyList<Scene> Scenes { get; }

    /// <summary>See <see cref="SceneSplit.Problems"/>.</summary>
    IReadOnlyList<string> Problems { get; }

    /// <summary>Whether the scenes can be produced.</summary>
    bool IsValid { get; }

    /// <summary>The whole narration (scenes joined by blank lines).</summary>
    string Narration { get; }
}
