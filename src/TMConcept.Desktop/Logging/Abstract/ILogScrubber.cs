namespace TMConcept.Desktop.Logging;

/// <summary>What <see cref="LogScrubber"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface ILogScrubber
{
    /// <summary>
    /// The same scrubber that also masks <paramref name="names"/> (profile names, concept and video titles) as <c>&lt;name&gt;</c>, as whole
    /// words, ignoring case; names shorter than three characters are left (they would mask ordinary words).
    /// </summary>
    ILogScrubber WithNames(IEnumerable<string> names);

    /// <summary>The text with folders, known names, e-mail addresses and secrets masked.</summary>
    string Scrub(string? text);
}
