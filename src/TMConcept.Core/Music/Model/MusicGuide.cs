namespace TMConcept.Core.Music;

/// <summary>The guide of a video's music model for its coding model (music 4; <see cref="IMusicGuide"/>), made before anything is paid for.</summary>
/// <param name="Text">The model's usage guide.</param>
/// <param name="Ask">What to write for the piece, one line per field.</param>
/// <param name="Fields">The fields the coding model may fill.</param>
public sealed record MusicGuide(string Text, string Ask, MusicPromptField Fields) : IMusicGuide;
