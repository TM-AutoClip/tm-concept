using System.Text.Json.Nodes;
using TMConcept.Core.Documents;
using TMConcept.Core.Profiles;

namespace TMConcept.Core.Concepts;

/// <summary>The AI edit prompt of a concept (<see cref="ConceptPromptBuilder"/>).</summary>
public interface IEditPrompts
{
    /// <summary>Builds the AI edit prompt.</summary>
    ConceptPrompt BuildEdit(ConceptEditPromptInput input);

    /// <summary>The schema of an edited concept (its content stays free text).</summary>
    JsonObject Schema();
}
