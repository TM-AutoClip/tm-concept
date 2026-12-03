namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="CleanedPiece"/> (code layout: every record is bound to a contract of its own).</summary>
public interface ICleanedPiece
{
    /// <summary>The cleaned copy (moved into Müziklerim).</summary>
    string File { get; }

    /// <summary>The piece it was made from (it stays in Müziklerim).</summary>
    MyMusicEntry Source { get; }

    /// <summary>The cleaner's key.</summary>
    string Cleaner { get; }

    /// <summary>The copy's name (empty = the original's).</summary>
    string Title { get; }
}
