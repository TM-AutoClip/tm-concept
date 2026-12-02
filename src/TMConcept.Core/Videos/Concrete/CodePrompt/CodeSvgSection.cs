namespace TMConcept.Core.Videos;

/// <summary>
/// SVG: the check allows exactly the SVG (and xlink) namespace written as one whole literal; a model that only read "no web addresses"
/// built it from pieces ("http:" alone is refused) and then turned to DOMParser (refused too), so the video failed twice (0.1.10).
/// The check reads comments too (on purpose, see EngineCodeCheck), so a harmless "// no innerHTML" would be refused: the rule says so.
/// The repair request repeats the same rule (<see cref="VideoCodeRepair"/>).
/// </summary>
public sealed class CodeSvgSection : VideoCodePromptSectionBase
{
    /// <summary>The rule's text.</summary>
    public const string Rule =
        $"SVG is allowed: create its elements with document.createElementNS(\"{Engines.EngineCodeCheck.SvgNamespace}\", name), writing that " +
        $"namespace as ONE whole string exactly like this (\"{Engines.EngineCodeCheck.XlinkNamespace}\" is allowed the same way); never build " +
        "it from pieces and write no other address. Never parse markup: no innerHTML, outerHTML, insertAdjacentHTML, DOMParser, " +
        "createContextualFragment or document.write; build every element with createElement / createElementNS and set texts with textContent. " +
        "Never write these API names or any other web address (only the namespaces above are allowed) anywhere in the file, comments " +
        "included: the check reads comments too.";

    /// <inheritdoc />
    public override int Order => 80;

    /// <inheritdoc />
    protected override string? Write(VideoCodeContext context) => Rule;
}
