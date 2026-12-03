using TMConcept.Core.Tools;
using TMConcept.Tests.Speech;

namespace TMConcept.Tests.Fakes;

/// <summary>The test's real ffmpeg (<paramref name="path"/>) as the app's installed one; every other tool is missing.</summary>
internal sealed class InstalledFfmpegTools(string path) : StatusOnlyTools
{
    /// <inheritdoc />
    public override ToolStatus Status(ToolKind tool) =>
        new(tool, tool == ToolKind.Ffmpeg, "test", tool == ToolKind.Ffmpeg ? path : string.Empty, "test");
}
