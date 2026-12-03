namespace TMConcept.Core.Music;

/// <summary>What a video's generated piece is asked to be (music 3, <see cref="IVideoMusicBrief"/>).</summary>
/// <param name="Form">The form the piece is composed from.</param>
/// <param name="Names">The on-screen names of the lyric tags.</param>
/// <param name="Bpm">The tempo of the hints.</param>
/// <param name="Theme">What the piece is about.</param>
public sealed record VideoMusicAsk(IMusicPromptForm Form, IMusicTagNames Names, int Bpm, string Theme) : IVideoMusicAsk;
