using System.Text.Json.Nodes;
using TMConcept.Core.Documents;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The "Find topics" prompt of the documents (<see cref="ConceptPromptBuilder"/>).</summary>
public interface IDocumentTopicPrompts
{
    /// <summary>Builds the prompt that finds topics in the documents.</summary>
    ConceptPrompt BuildDocumentTopics(DocumentTopicPromptInput input);

    /// <summary>The version of the documents prompt in <paramref name="language"/> (for the log).</summary>
    string DocumentPromptVersion(string language);

    /// <summary>The schema of the found topics.</summary>
    JsonObject DocumentTopicSchema();
}
