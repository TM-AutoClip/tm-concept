namespace TMConcept.Core.Tools;

/// <summary>Values of <see cref="ToolStatus.Source"/> that the app reads (the report names them).</summary>
public static class ToolSources
{
    /// <summary>A tool that came from the PATH because its pinned download was not usable.</summary>
    public const string Fallback = "fallback";
}
