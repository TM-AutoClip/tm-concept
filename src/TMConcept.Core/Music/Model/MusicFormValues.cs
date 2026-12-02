namespace TMConcept.Core.Music;

/// <summary>
/// What the music form holds (S2, 28 Nov 2026), for <see cref="IMusicSourceHandler.Compose"/>: every part, whatever the source; the chosen
/// source takes the parts it uses. The levels are already inside the form's bounds.
/// </summary>
/// <param name="File">The own file's full path (kept for every source, so choosing the own file again finds it).</param>
/// <param name="Attribution">The attribution the track asks for.</param>
/// <param name="Instrumental">Generated music without words.</param>
/// <param name="LevelDb">The music's level where nobody speaks (dB).</param>
/// <param name="DuckDb">How much lower the music is under narration (dB).</param>
/// <param name="FadeOutSeconds">The fade-out at the end of the video.</param>
/// <param name="LibraryTrack">The library or Openverse track picked (null = the concept chooses).</param>
/// <param name="MyTrack">The piece of "Müziklerim" chosen.</param>
/// <param name="LocalModel">The local music model's key ("provider/id").</param>
/// <param name="OnlineModel">The online music model's key.</param>
public sealed record MusicFormValues(string File, string Attribution, bool Instrumental, double LevelDb, double DuckDb, double FadeOutSeconds,
    MusicTrack? LibraryTrack, MusicTrack? MyTrack, string LocalModel, string OnlineModel) : IMusicFormValues;
