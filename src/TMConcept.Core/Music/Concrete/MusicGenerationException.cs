using TMConcept.Core.Diagnostics;

namespace TMConcept.Core.Music;

/// <summary>A music model could not make the piece (0.1.46, C5): its process ended badly, its answer had no audio, or its file is missing.</summary>
public sealed class MusicGenerationException : ConceptException
{
    /// <summary>Creates.</summary>
    public MusicGenerationException()
    {
    }

    /// <summary>Creates with a message.</summary>
    public MusicGenerationException(string message)
        : base(message)
    {
    }

    /// <summary>Creates with a message and its cause.</summary>
    public MusicGenerationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>What kind of failure it is.</summary>
    public MusicFailure Code { get; init; } = MusicFailure.Music;

    /// <summary>
    /// What the pieces made before the failure cost (review of music 1: a length made in pieces bills every piece it made, so a later piece's
    /// failure, a piece too short to join or a failed join still counts them in the month's spending; 0 = nothing was billed).
    /// </summary>
    public decimal ChargedUsd { get; init; }

    /// <summary>Whether <see cref="ChargedUsd"/> is exact (every billed piece's price was); false when one of them was worked out from its length.</summary>
    public bool ChargedExact { get; init; } = true;
}
