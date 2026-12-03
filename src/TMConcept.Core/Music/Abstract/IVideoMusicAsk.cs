namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="VideoMusicAsk"/> (code layout: every record of the video path is bound to a contract of its own).</summary>
public interface IVideoMusicAsk
{
    /// <summary>The form the piece is composed from (the profile's, with the hints in what it leaves open).</summary>
    IMusicPromptForm Form { get; }

    /// <summary>The on-screen names of the lyric tags the form's words were written with.</summary>
    IMusicTagNames Names { get; }

    /// <summary>The tempo of the hints (beats per minute), sent when the model is asked no tempo in its prompt.</summary>
    int Bpm { get; }

    /// <summary>What the piece is about (its name in "Müziklerim": the form's words, else its details, else the hints' mood and style).</summary>
    string Theme { get; }
}
