using System.Text.Json.Nodes;

namespace TMConcept.Core.Concepts;

/// <summary>
/// A built prompt: the fixed part (rules, channel content; cached), the changing part (the profile's past, the request) and the answer schema.
/// <see cref="Version"/> (0.1.72): the prompt version kept with every concept it writes (<see cref="Concept.PromptVersion"/>).
/// </summary>
public sealed record ConceptPrompt(string System, string User, JsonObject Schema) : IConceptPrompt
{
    /// <summary>The prompt version ("concepts@2/history/full"; empty for a prompt built without one).</summary>
    public string Version { get; init; } = string.Empty;
}
