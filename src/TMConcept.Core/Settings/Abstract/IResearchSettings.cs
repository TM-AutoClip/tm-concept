using TMConcept.Core.Research;

namespace TMConcept.Core.Settings;

/// <summary>The read side of <see cref="ResearchSettings"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IResearchSettings
{
    /// <summary>Wikipedia is asked (no key).</summary>
    bool Wikipedia { get; }

    /// <summary>Wikidata is asked (no key).</summary>
    bool Wikidata { get; }

    /// <summary>Tavily is asked (only with a saved key).</summary>
    bool Tavily { get; }

    /// <summary>Pages a run fetches at most.</summary>
    int Pages { get; }

    /// <summary>Extra languages read besides the profile's and English, as typed ("fr, de").</summary>
    string ExtraLanguages { get; }

    /// <summary>The fetched pages stay in the profile's documents after the run (else the ones the run added are deleted).</summary>
    bool KeepInLibrary { get; }

    /// <summary>The user's MCP servers are used at all (advanced; off by default).</summary>
    bool McpEnabled { get; }

    /// <summary>The user's MCP servers.</summary>
    List<McpServerSettings> McpServers { get; }
}
