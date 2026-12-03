namespace TMConcept.Core.Music;

/// <summary>A cleaned copy of a Müziklerim piece on its way into Müziklerim (music 5, <see cref="IMyMusic.AddCleanedAsync"/>).</summary>
/// <param name="File">The cleaned copy (moved into Müziklerim).</param>
/// <param name="Source">The piece it was made from (it stays in Müziklerim).</param>
/// <param name="Cleaner">The cleaner's key.</param>
/// <param name="Title">The copy's name (empty = the original's).</param>
public sealed record CleanedPiece(string File, MyMusicEntry Source, string Cleaner, string Title) : ICleanedPiece;
