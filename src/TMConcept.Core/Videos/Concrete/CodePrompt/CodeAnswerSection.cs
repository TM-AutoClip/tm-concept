namespace TMConcept.Core.Videos;

/// <summary>What the answer is: only the code of the single file, in one code block.</summary>
public sealed class CodeAnswerSection : VideoCodePromptSectionBase
{
    private const string Words = """
        Return ONLY the code of the single file, in one code block. No explanations.
        """;

    /// <inheritdoc />
    public override int Order => 100;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => Words;
}
