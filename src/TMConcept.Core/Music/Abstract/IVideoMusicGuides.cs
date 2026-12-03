using TMConcept.Core.Models;

namespace TMConcept.Core.Music;

/// <summary>
/// The guide of a video's generated music (music 4, 3 Dec 2026; TODO "Müzik üretimi" (6)): the chosen music model's usage guide with the
/// setting values its piece is made with (<see cref="IMusicModelSettings"/>, the same the music step reads) and what the coding model may ask
/// of the piece (<see cref="IMusicPieceFormat"/>). Made once when the music is prepared, before anything is paid for; the scene plan call and
/// the image prompt call carry it. Review of music 4: the video's form decides whether the piece sings (<see cref="IMusicProducer.Sung"/>, the
/// rule the estimate, the length plan and the piece itself follow), so the guide says the singing and the length the piece will have.
/// </summary>
public interface IVideoMusicGuides
{
    /// <summary>The guide of <paramref name="model"/> for a piece asked with <paramref name="form"/>; null when no generator gives it a music model.</summary>
    Task<IMusicGuide?> ForAsync(CatalogModel model, IMusicPromptForm form, CancellationToken cancellationToken);
}
