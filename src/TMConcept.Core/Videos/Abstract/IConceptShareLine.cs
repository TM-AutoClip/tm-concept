namespace TMConcept.Core.Videos;

/// <summary>The read side of <see cref="ConceptShareLine"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IConceptShareLine
{
    /// <summary>Where it comes from.</summary>
    ConceptShareKind Kind { get; }

    /// <summary>The share (0 when unknown, hand-written or counted with the first version).</summary>
    decimal Usd { get; }

    /// <summary>The run's cost was exact (reported usage), not computed from unit prices.</summary>
    bool Exact { get; }

    /// <summary>What the whole run cost; <c>null</c> when the run is not known.</summary>
    decimal? RunUsd { get; }

    /// <summary>The concepts the run kept; <c>null</c> when the run is not known.</summary>
    int? Kept { get; }

    /// <summary>The share is a known amount that belongs to this video (recorded or worked out from the run).</summary>
    bool Known { get; }
}
