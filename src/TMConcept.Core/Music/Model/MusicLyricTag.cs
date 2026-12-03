namespace TMConcept.Core.Music;

/// <summary>A tag a music model's words understand (music 2): the app's key and what the model gets.</summary>
/// <param name="Key">The app's key of the tag (<c>chorus</c>).</param>
/// <param name="Written">What the model gets, with its brackets (<c>[Chorus]</c>).</param>
public sealed record MusicLyricTag(string Key, string Written) : IMusicLyricTag
{
    /// <inheritdoc />
    public string Inner => Written.Trim().TrimStart('[').TrimEnd(']').Trim();
}
