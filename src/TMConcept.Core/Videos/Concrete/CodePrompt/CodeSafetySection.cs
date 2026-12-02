namespace TMConcept.Core.Videos;

/// <summary>The harmless-looking forms the safety check refuses (names, escapes, addresses, from/import before a quoted text), so a correct design is not rejected.</summary>
public sealed class CodeSafetySection : VideoCodePromptSectionBase
{
    private const string Words = """
        The code passes an automatic safety check. Write plain drawing code only, and also avoid these harmless forms the check refuses:
        no variable, parameter or property named location, top, parent, opener or process; no escape sequences for ASCII characters
        (write the character itself; "—" or "·" may be written directly); no web addresses; no words "from" or "import" followed by a
        quoted text anywhere, comments included (write comments without quotes).
        """;

    /// <inheritdoc />
    public override int Order => 70;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => Words;
}
