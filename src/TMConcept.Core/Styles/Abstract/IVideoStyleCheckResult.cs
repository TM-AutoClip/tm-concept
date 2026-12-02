namespace TMConcept.Core.Styles;

/// <summary>The read side of <see cref="VideoStyleCheckResult"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoStyleCheckResult
{
    /// <summary>The code with every colour outside the palette replaced by its nearest palette colour (unchanged when none was).</summary>
    string Code { get; }

    /// <summary>What breaks the template (empty = passed); each one goes to the single repair like a safety finding.</summary>
    IReadOnlyList<string> Findings { get; }

    /// <summary>The colours that were replaced ("#ff0000 → #E5383B (accent)"), for the log.</summary>
    IReadOnlyList<string> Fixes { get; }
}
