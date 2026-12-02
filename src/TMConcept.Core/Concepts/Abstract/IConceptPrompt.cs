using System.Text.Json.Nodes;

namespace TMConcept.Core.Concepts;

/// <summary>The read side of <see cref="ConceptPrompt"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptPrompt
{
    /// <summary>See <see cref="ConceptPrompt.System"/>.</summary>
    string System { get; }

    /// <summary>See <see cref="ConceptPrompt.User"/>.</summary>
    string User { get; }

    /// <summary>See <see cref="ConceptPrompt.Schema"/>.</summary>
    JsonObject Schema { get; }

    /// <summary>The prompt version ("concepts@2/history/full"; empty for a prompt built without one).</summary>
    string Version { get; }
}
