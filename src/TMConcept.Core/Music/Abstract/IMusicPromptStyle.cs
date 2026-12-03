namespace TMConcept.Core.Music;

/// <summary>
/// How a music model wants its prompt laid out (music 2, 3 Dec 2026; the plan's <c>Compose</c>: "etiket listesi mi, cümle mi, hangi alan
/// nereye"): a description (MusicGen, AudioLDM 2, Lyria…) or a tag list (SongGeneration, YuE). Each model's sealed class chooses its style;
/// a model that wants another layout gets a new style class, nothing else changes.
/// </summary>
public interface IMusicPromptStyle
{
    /// <summary>What the model gets for <paramref name="parts"/>.</summary>
    IMusicPrompt Compose(IMusicPromptParts parts);

    /// <summary>
    /// How the prompt is laid out, in a few English words for the coding model's music guide (music 4, 3 Dec 2026; TODO "Müzik üretimi" (6):
    /// <see cref="IMusicModelGuide"/>): each style says its own layout, so a new style needs no change of the guide.
    /// </summary>
    string Layout { get; }
}
