namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="GeneratedMusic"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IGeneratedMusic
{
    /// <summary>The piece (full path; mp3, wav or flac).</summary>
    string File { get; }

    /// <summary>What it cost (0 for the local model).</summary>
    decimal Usd { get; }

    /// <summary>Whether <paramref name="Usd"/> is exact (a price per piece) or worked out from the length (a price per minute).</summary>
    bool Exact { get; }
}
