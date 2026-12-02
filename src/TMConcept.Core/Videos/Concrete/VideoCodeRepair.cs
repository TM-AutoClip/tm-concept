using System.Globalization;
using System.Text;
using TMConcept.Core.Engines;

namespace TMConcept.Core.Videos;

/// <summary>
/// The repair requests of the video code call (code layout 2: were static methods of <see cref="VideoCodePrompt"/>; same texts): after a
/// rejected safety or template check, and after a failed render. One repair only.
/// </summary>
public sealed class VideoCodeRepair : IVideoCodeRepair
{
    /// <summary>
    /// The repair request after a rejected safety or template check: every finding with what to do instead, and a minimal file of the engine
    /// that passes (<see cref="IVideoEngine.SampleCode"/>) to keep the structure from. A small model that only read "HTML injection (use
    /// textContent)" broke the required structure in its repair (0.1.23).
    /// </summary>
    public string Request(IVideoEngine engine, string code, IReadOnlyList<string> findings)
    {
        ArgumentNullException.ThrowIfNull(engine);
        ArgumentNullException.ThrowIfNull(findings);
        var problem = new StringBuilder();
        foreach (var finding in findings)
        {
            problem.Append("- ").Append(finding);
            if (Fix(finding) is { Length: > 0 } fix)
            {
                problem.Append("\n  Fix: ").Append(fix);
            }

            problem.Append('\n');
        }

        var required = engine.Dialect.RequiredExportDescription;
        problem.Append(CultureInfo.InvariantCulture, $"The file must keep this structure: {required}. A minimal file of this engine that passes the check (keep its ")
            .Append("structure, add your design):\n```\n").Append(engine.SampleCode.Trim()).Append("\n```");
        return Request(code, problem.ToString());
    }

    /// <inheritdoc />
    public string Fix(string finding)
    {
        ArgumentNullException.ThrowIfNull(finding);
        return finding switch
        {
            _ when finding.Contains("HTML injection", StringComparison.Ordinal) =>
                "create every element with document.createElement and set its text with element.textContent; remove every innerHTML, outerHTML, insertAdjacentHTML, DOMParser and document.write, also from comments.",
            _ when finding.StartsWith("Required structure missing", StringComparison.Ordinal) =>
                "write exactly that structure into the file (see the minimal file below).",
            _ when finding.Contains("Module syntax", StringComparison.Ordinal) || finding.StartsWith("Import not allowed", StringComparison.Ordinal) =>
                "remove the import / export lines; use only what the engine contract names.",
            _ when finding.Contains("hidden text", StringComparison.Ordinal) =>
                "write the characters themselves, never as escape sequences or character codes.",
            _ when finding.Contains("address", StringComparison.Ordinal) || finding.Contains("network", StringComparison.Ordinal) =>
                "remove it: the code draws only from the input, with no address and no request.",
            _ when finding.Contains("another page or window", StringComparison.Ordinal) =>
                "rename the variable or property (no location, top, parent, opener) and never touch the page's location.",
            _ when finding.Contains("progress bar", StringComparison.Ordinal) =>
                "remove it: the app draws the progress bar itself.",
            _ when finding.StartsWith(Engines.ImageUseCheck.FindingStart, StringComparison.Ordinal) =>
                "every scene with an image shows it full frame (cover) with a slow zoom, as the minimal file below does; put at most a few accents over it.",
            _ => string.Empty,
        };
    }

    /// <inheritdoc />
    public string Request(string code, string problem) => $"""
        The code below failed. Problem:
        {Core.Text.TextClean.Clean(problem, 3000)}

        Fix it and return the whole corrected file in one code block. Keep the same rules (also the names and forms the safety check refuses).
        Do not explain the fix in comments: never write a refused API name or any other web address (only the SVG namespaces below are allowed) anywhere, comments included.
        {CodeSvgSection.Rule}

        ```
        {code}
        ```
        """;
}
