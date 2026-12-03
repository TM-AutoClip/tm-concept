namespace TMConcept.Core.Music;

/// <summary>
/// The plain tag list (music 2; <see cref="TagListMusicPromptStyleBase"/>): SongGeneration (<c>", "</c>, closed by <c>"."</c>) and YuE 1
/// (separated by spaces).
/// </summary>
/// <param name="separator">What joins the tags.</param>
/// <param name="end">What closes the list (empty = nothing).</param>
public sealed class TagListMusicPromptStyle(string separator, string end = "") : TagListMusicPromptStyleBase(separator, end);
