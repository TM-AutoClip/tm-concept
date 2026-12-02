namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="GeneratedPiece"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IGeneratedPiece
{
    /// <summary>The made file (moved into the collection).</summary>
    string File { get; }

    /// <summary>Its name (empty = the file's name).</summary>
    string Title { get; }

    /// <summary>The model's key ("provider/id").</summary>
    string Model { get; }

    /// <summary>The prompt as the user wrote it.</summary>
    string Prompt { get; }

    /// <summary>The reference sound's file name (empty = none).</summary>
    string ReferenceName { get; }

    /// <summary>What it cost.</summary>
    decimal Usd { get; }

    /// <summary>The tempo asked for (0 = none).</summary>
    int Bpm { get; }
}
