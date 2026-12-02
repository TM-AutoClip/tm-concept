namespace TMConcept.Core.Videos;

/// <summary>
/// The short checklist of a code model on this computer, at the end: the rules small models break most, then what the file must be in the
/// engine's mode (1 Dec 2026 review: the strict mode names the single template call, not the free-code structure). A small local model
/// (0.1.23, the developer's full local run with Qwen 3.5 4B) wrote the whole file on one line with innerHTML and without the timeline
/// registration, twice. Not there for a model that does not run here.
/// </summary>
public sealed class CodeChecklistSection : VideoCodePromptSectionBase
{
    /// <inheritdoc />
    public override int Order => 110;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context)
    {
        if (!context.Local)
        {
            return null;
        }

        var required = context.Engine.Dialect.ModeDescription(context.Mode);
        return $"""
            Checklist before you answer (the check refuses the whole file for any one of these):
            1. One statement per line; never put the whole file on one line.
            2. Text only with element.textContent; never innerHTML or any other markup string.
            3. No fetch, no addresses, no import of anything not named above.
            4. The file must contain: {required}.
            """;
    }
}
