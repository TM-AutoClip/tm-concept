using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IVideoMusicGuides" />
public sealed class VideoMusicGuides(IMusicProducer producer, IMusicModelSettings settings, IMusicModelGuide guides, IMusicPieceFormat pieces) : IVideoMusicGuides
{
    /// <inheritdoc />
    public async Task<IMusicGuide?> ForAsync(CatalogModel model, IMusicPromptForm form, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(form);
        if (producer.Model(model) is not { } music)
        {
            return null;
        }

        // The app's one "sung" rule with the video's form (the words the user wrote, or a model that writes its own when not instrumental).
        var sung = producer.Sung(model, form.Instrumental, form.Lyrics);
        var values = await settings.LoadAsync(music, cancellationToken).ConfigureAwait(false);
        var fields = pieces.Writable(music.Abilities.Fields);
        return new MusicGuide(guides.Write(music, values, sung), pieces.Ask(fields), fields);
    }
}
