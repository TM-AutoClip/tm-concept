namespace TMConcept.Core.Music;

/// <summary>
/// A song description that also asks for its length (review of music 2; <see cref="SongMusicPromptStyleBase"/>): Lyria 3.5 has no length
/// field, and its guide says "You can influence the duration by specifying it in your prompt" ("create a 2-minute song"; aistudio.google.com's
/// music generation page, read again on 3 Dec 2026). Before this the Müzik üret page asked it for no length at all. The length is the planned
/// piece (<see cref="IMusicPromptParts.Seconds"/>): "a 120-second song", "a 60-second piece" without words.
/// </summary>
public sealed class SongLengthMusicPromptStyle : SongMusicPromptStyleBase
{
    /// <inheritdoc />
    public override string Layout =>
        "one song description of short phrases separated by commas with its length said in it (\"a 120-second piece\"); words to sing follow it inside the same prompt";

    /// <inheritdoc />
    protected override string Length(IMusicPromptParts parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        return parts.Seconds <= 0 ? string.Empty : "a " + Seconds(parts.Seconds) + (parts.Sung ? "-second song" : "-second piece");
    }
}
