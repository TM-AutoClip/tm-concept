using System.Text.Json.Nodes;
using TMConcept.Core.Documents;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The topic suggestion prompt (<see cref="ConceptPromptBuilder"/>).</summary>
public interface ITopicPrompts
{
    /// <summary>Builds the topic suggestion prompt.</summary>
    ConceptPrompt BuildTopics(TopicPromptInput input);

    /// <summary>The schema of the suggested topics.</summary>
    JsonObject TopicSchema();
}
