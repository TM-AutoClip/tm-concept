namespace TMConcept.Core.Music;

/// <summary>
/// The names the user may write a lyric tag with (music 2): the tag's names in the interface's language (<c>[koro]</c>, <c>[yükselerek]</c>;
/// the screen builds them from its texts) and its own key. A name is matched without case and Turkish letters folded.
/// </summary>
public interface IMusicTagNames
{
    /// <summary>The tag key named <paramref name="name"/> (without its brackets); null when no tag has that name.</summary>
    string? KeyOf(string name);
}
