namespace TMConcept.Core.Concepts;

/// <summary>Limits of concepts and of a generation run.</summary>
public static class ConceptLimits
{
    /// <summary>Fewest concepts in one request.</summary>
    public const int CountMin = 1;

    /// <summary>Most concepts in one request.</summary>
    public const int CountMax = 100;

    /// <summary>Most concepts of one ticked topic (release 3, the developer's decision 5 of 29 Nov 2026: "1-3 concepts per topic").</summary>
    public const int PerTopicMax = 3;

    /// <summary>
    /// Most concepts per model call (a request of 50 runs as 20 + 20 + 10 at most; a long script at a high effort gets smaller batches, see
    /// <see cref="ConceptOutputBudget.BatchSize"/>).
    /// </summary>
    public const int BatchSize = 20;

    /// <summary>Longest title.</summary>
    public const int TitleMax = 90;

    /// <summary>Longest title accepted from a model before it is cut.</summary>
    public const int TitleHardMax = 160;

    /// <summary>Longest concept type accepted from a model's answer (an id such as "myth-fact"; anything longer is no known type).</summary>
    public const int TypeMax = 40;

    /// <summary>Longest summary.</summary>
    public const int SummaryMax = 600;

    /// <summary>
    /// Longest content (voice-over script with scene lines). Release 4: 24 000; a 15-minute script is about 16 000 (Turkish) to 18 500
    /// (English) characters with its scene lines, so 12 000 cut a long concept.
    /// </summary>
    public const int ContentMax = 24000;

    /// <summary>Longest extra prompt.</summary>
    public const int ExtraPromptMax = 1000;
}
