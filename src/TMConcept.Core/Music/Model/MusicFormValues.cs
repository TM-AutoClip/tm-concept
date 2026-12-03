namespace TMConcept.Core.Music;

/// <summary>
/// What the music form holds (S2, 28 Nov 2026), for <see cref="IMusicSourceHandler.Compose"/>: every part, whatever the source; the chosen
/// source takes the parts it uses. The levels are already inside the form's bounds. Music 3 (3 Dec 2026): one music model of the one list
/// (local and online together), the prompt form of generated music and the ducking as a share of the level.
/// </summary>
/// <param name="File">The own file's full path (kept for every source, so choosing the own file again finds it).</param>
/// <param name="Attribution">The attribution the track asks for.</param>
/// <param name="LevelDb">The music's level where nobody speaks (dB).</param>
/// <param name="DuckPercent">How much lower the music is under narration (0–100 % of its level).</param>
/// <param name="FadeOutSeconds">The fade-out at the end of the video.</param>
/// <param name="LibraryTrack">The library or Openverse track picked (null = the concept chooses).</param>
/// <param name="MyTrack">The piece of "Müziklerim" chosen.</param>
/// <param name="Model">The music model's key ("provider/id"; empty = none chosen).</param>
/// <param name="Form">The prompt form of generated music (kept for every source, so choosing generated music again finds it).</param>
/// <param name="TagNames">The names on screen of the chosen model's lyric tags (tag key → its names).</param>
public sealed record MusicFormValues(string File, string Attribution, double LevelDb, double DuckPercent, double FadeOutSeconds,
    MusicTrack? LibraryTrack, MusicTrack? MyTrack, string Model, MusicPromptForm Form, IReadOnlyDictionary<string, IReadOnlyList<string>> TagNames)
    : IMusicFormValues;
