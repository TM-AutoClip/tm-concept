namespace TMConcept.Core.PromptStyles;

/// <summary>
/// How the text prompts are written for a model (0.1.72, report "concept-konu-istem-yatay" §4): the full prompts for the large cloud models,
/// or the small model mode for small models on this computer (a short rule list, a few concepts per call, one JSON example, a closing
/// checklist). Until 0.1.71 a 4-billion local model got the long English rule list of the large cloud models and was asked for up to 20
/// concepts in one answer. A new mode is a new class; it is chosen by the rules (<see cref="IPromptStyleRule"/>), never by a branch.
/// </summary>
public interface IPromptStyle
{
    /// <summary>The mode's short name, part of the prompt version kept with every concept ("full", "small").</summary>
    string Key { get; }

    /// <summary>
    /// What is added to a prompt file's name for this mode ("" or "-small": <c>concepts-small.txt</c>); a prompt without such a file uses the
    /// full one.
    /// </summary>
    string TemplateSuffix { get; }

    /// <summary>The most concepts one call is asked for in this mode.</summary>
    int MaxConceptsPerCall { get; }
}
