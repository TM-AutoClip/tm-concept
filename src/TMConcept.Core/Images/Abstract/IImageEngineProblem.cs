namespace TMConcept.Core.Images;

/// <summary>The read side of <see cref="ImageEngineProblem"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IImageEngineProblem
{
    /// <summary>The video failure code it stops a video with (<see cref="ImageEngineProblems"/>; the screen words it).</summary>
    string Code { get; }

    /// <summary>What is missing, in English (the log and the end of the on-screen reason).</summary>
    string Detail { get; }
}
