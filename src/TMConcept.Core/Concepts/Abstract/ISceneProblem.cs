namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="SceneProblem"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface ISceneProblem
{
    /// <summary>See <see cref="SceneProblem.Kind"/>.</summary>
    SceneProblemKind Kind { get; }

    /// <summary>See <see cref="SceneProblem.Scene"/>.</summary>
    int Scene { get; }

    /// <summary>See <see cref="SceneProblem.Have"/>.</summary>
    int Have { get; }

    /// <summary>See <see cref="SceneProblem.Need"/>.</summary>
    int Need { get; }

    /// <summary>See <see cref="SceneProblem.Target"/>.</summary>
    int Target { get; }
}
