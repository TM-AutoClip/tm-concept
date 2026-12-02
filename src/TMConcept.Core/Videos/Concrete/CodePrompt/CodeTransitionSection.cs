namespace TMConcept.Core.Videos;

/// <summary>The scene transitions: a hard cut is never animated into, a fade is the program's, and the code reads each scene's transition from the input.</summary>
public sealed class CodeTransitionSection : VideoCodePromptSectionBase
{
    private const string Words = """
        A scene marked "hard cut" begins with a hard cut: no cross-fade, slide or other animated transition into it. A scene marked "fade"
        gets a short fade through black at its start from the program after the render: do not animate a transition into it yourself.
        Read each scene's transition from the input at render time ("cut", "fade" or empty) and never hard-code which scenes have one:
        the same code is rendered again later with edited transitions.
        """;

    /// <inheritdoc />
    public override int Order => 60;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => Words;
}
