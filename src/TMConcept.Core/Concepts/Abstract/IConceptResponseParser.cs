using System.Text.Json;

namespace TMConcept.Core.Concepts;

/// <summary>The contract of <see cref="ConceptResponseParser"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface IConceptResponseParser
{
    /// <summary>The label of the scene lines the program writes for a video in <paramref name="language"/> (the prompt's language).</summary>
    string SceneLabel(string language);

    /// <summary>Parses with the English scene label.</summary>
    ConceptParseResult Parse(string? answer);

    /// <summary>Parses; scene lists become text with <paramref name="sceneLabel"/> lines.</summary>
    ConceptParseResult Parse(string? answer, string sceneLabel);

    /// <summary>
    /// How many items of the list are complete so far in an answer that is still arriving (their closing brace came; not checked further).
    /// For the progress on the screen ("2 of 5 ready"); <see cref="Parse"/> decides what is kept.
    /// </summary>
    int CompleteCount(string? answer);
}
