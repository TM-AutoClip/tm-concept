using TMConcept.Core.Engines;

namespace TMConcept.Core.Videos;

/// <summary>The repair requests of the video code call (code layout 2: a service from DI, were static methods of <see cref="VideoCodePrompt"/>).</summary>
public interface IVideoCodeRepair
{
    /// <summary>
    /// The repair request after a rejected safety or template check: every finding with what to do instead, and a minimal file of the engine
    /// that passes (<see cref="IVideoEngine.SampleCode"/>) to keep the structure from.
    /// </summary>
    string Request(IVideoEngine engine, string code, IReadOnlyList<string> findings);

    /// <summary>The repair request after a rejected check or a failed render (one repair only).</summary>
    string Request(string code, string problem);

    /// <summary>What to do instead of what a finding names (empty when the finding says it already).</summary>
    string Fix(string finding);
}
