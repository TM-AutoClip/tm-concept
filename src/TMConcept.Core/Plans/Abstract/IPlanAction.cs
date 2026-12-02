namespace TMConcept.Core.Plans;

/// <summary>The read side of <see cref="PlanAction"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IPlanAction
{
    /// <summary>The kind (<see cref="PlanActions"/>).</summary>
    string Type { get; }

    /// <summary>Start point (path, arrow).</summary>
    string From { get; }

    /// <summary>End point (path, arrow).</summary>
    string To { get; }

    /// <summary>Points the path goes through, in order.</summary>
    List<string> Via { get; }

    /// <summary>The point of a pin, label, highlight or counter.</summary>
    string At { get; }

    /// <summary>A short label shown with it (video language).</summary>
    string Label { get; }

    /// <summary>The words of a label or a text action.</summary>
    string Text { get; }

    /// <summary>What travels along a path in lively motion (<see cref="PlanActions.Walkers"/>).</summary>
    string Walker { get; }

    /// <summary>A dashed path (a planned or uncertain route).</summary>
    bool Dashed { get; }

    /// <summary>ISO 3166-1 alpha-3 code of a map country (country).</summary>
    string Country { get; }

    /// <summary>Size of a highlight, a fraction of the shorter side (0 = the default).</summary>
    double Size { get; }

    /// <summary>Where a counter starts.</summary>
    double? FromValue { get; }

    /// <summary>Where a counter ends.</summary>
    double? Value { get; }

    /// <summary>Text after a counter's number ("%", " km").</summary>
    string Suffix { get; }
}
