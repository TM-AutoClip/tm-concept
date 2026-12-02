namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicEstimate"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IMusicEstimate
{
    /// <summary>The length asked (a model with a fixed piece length makes that; a shorter piece is looped, never a second one made).</summary>
    int Seconds { get; }

    /// <summary>What the piece costs (0 for a local model).</summary>
    decimal Usd { get; }

    /// <summary>Whether <paramref name="Usd"/> is exact (a price per piece) or worked out from the length (a price per minute).</summary>
    bool Exact { get; }
}
