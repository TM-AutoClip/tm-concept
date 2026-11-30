namespace TMConcept.Core.ConceptTypes;

/// <summary>
/// The stored ids of the concept types (<see cref="Concepts.Concept.ConceptType"/>; an id is kept, never a shown name). A new type is a new id,
/// a new class and its prompt files (<c>ConceptTypes/Files/&lt;lang&gt;/&lt;id&gt;.txt</c>).
/// </summary>
public static class ConceptTypeIds
{
    /// <summary>The model chooses the type of each concept (the page's first choice).</summary>
    public const string Auto = "";

    /// <summary>One story with a turn.</summary>
    public const string Story = "story";

    /// <summary>A ranked countdown ("5 …").</summary>
    public const string List = "list";

    /// <summary>A question or riddle solved step by step.</summary>
    public const string Mystery = "mystery";

    /// <summary>A calm documentary: context, cause, consequence.</summary>
    public const string Documentary = "documentary";

    /// <summary>Two things side by side.</summary>
    public const string Comparison = "comparison";

    /// <summary>A popular belief checked against the facts.</summary>
    public const string MythFact = "myth-fact";

    /// <summary>"What if it had gone the other way".</summary>
    public const string WhatIf = "what-if";

    /// <summary>One ordinary day of a person of the subject.</summary>
    public const string DayInLife = "day-in-life";

    /// <summary>How or why something works, step by step.</summary>
    public const string Explainer = "explainer";
}
