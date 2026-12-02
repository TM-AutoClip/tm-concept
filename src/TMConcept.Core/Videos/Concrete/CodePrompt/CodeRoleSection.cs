namespace TMConcept.Core.Videos;

/// <summary>The role: a motion designer who writes video code for a social media channel.</summary>
public sealed class CodeRoleSection : VideoCodePromptSectionBase
{
    private const string Words = """
        You are a motion designer who writes video code. Make a clean, modern, readable animated video for a social media channel.
        """;

    /// <inheritdoc />
    public override int Order => 10;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => Words;
}
