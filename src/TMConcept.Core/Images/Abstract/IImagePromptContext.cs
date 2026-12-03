using TMConcept.Core.Profiles;
using TMConcept.Core.Scenes;

namespace TMConcept.Core.Images;

/// <summary>
/// The context of a video's image prompts (0.1.72): the scenes' narration sentences, the channel content, the content kind's image line and the
/// palette (<see cref="ImagePromptExtras"/>). One service, so the image step and its estimate send the same prompt.
/// </summary>
public interface IImagePromptContext
{
    /// <summary>
    /// The extras of <paramref name="scenes"/> of <paramref name="profile"/> with the video's <paramref name="settings"/> (null = no template:
    /// no palette); <paramref name="music"/>: the call also chooses the music (a video the app does not plan, with music chosen for it);
    /// <paramref name="guide"/> (music 4): the generated piece's music model guide (only with <paramref name="music"/>; null = library music).
    /// </summary>
    ImagePromptExtras For(Profile profile, IReadOnlyList<Scene> scenes, Styles.IVideoSettings? settings, bool music, Music.IMusicGuide? guide = null);
}
