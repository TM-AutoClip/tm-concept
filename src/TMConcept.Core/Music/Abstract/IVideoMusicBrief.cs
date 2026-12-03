using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Music;

/// <summary>
/// What a video's generated piece is asked to be (music 3, 3 Dec 2026; TODO "video sayfası müziği" (4)): the profile's music form
/// (<see cref="VideoMusic.Form"/>, filled on the video page with the "Müzik üret" page's component) leads, and the scene plan's music hints
/// (<see cref="IMusicPromptBuilder.Choose"/>) fill only what it leaves open — a mood when it names none, a style as the genre when it has
/// neither words nor a genre, a tempo when it asks none and its genre has no range, and the app's bed words ("background music for a narrated
/// video, steady and unobtrusive under a voice-over…") when it has no words. A form with nothing in it is the bed the app made before the form (the
/// hints' mood and style, the narration's tempo). The theme names the piece in "Müziklerim".
/// </summary>
public interface IVideoMusicBrief
{
    /// <summary>The form, the tag names and the theme of a video's piece of <paramref name="music"/> with the scene plans' <paramref name="hints"/>.</summary>
    IVideoMusicAsk Of(IVideoMusic music, IReadOnlyList<MusicHint?> hints, ITempoProfile tempo);
}
