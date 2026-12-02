using TMConcept.Core.Research;
using TMConcept.Core.Settings;

namespace TMConcept.Documents.Research;

/// <summary>The research backends a run uses, from its settings (the app's own, Tavily with a key, the user's MCP servers).</summary>
public interface IResearchBackendSet
{
    /// <summary>The backends of one run (dispose them after it).</summary>
    Task<IReadOnlyList<IResearchBackend>> ForRunAsync(ResearchSettings settings, CancellationToken cancellationToken);

    /// <summary>Whether a Tavily key is saved.</summary>
    Task<bool> HasKeyAsync(CancellationToken cancellationToken);
}
