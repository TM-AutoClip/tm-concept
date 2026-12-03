namespace TMConcept.Core.Music;

/// <summary>
/// What a music source asks of the music form (S2, 28 Nov 2026): the form shows the parts its chosen source names, so a new source reuses the
/// parts it needs instead of a new branch on the source. <see cref="None"/> = no music.
/// </summary>
[Flags]
public enum MusicInputs
{
    /// <summary>Nothing (no music: the levels are hidden too).</summary>
    None = 0,

    /// <summary>The level, ducking and fade-out (every source that plays music).</summary>
    Levels = 1,

    /// <summary>The user's own file and its attribution.</summary>
    File = 2,

    /// <summary>A track of the ready library or an Openverse search.</summary>
    LibraryTrack = 4,

    /// <summary>A piece of "Müziklerim".</summary>
    MyTrack = 8,

    /// <summary>
    /// A music model of the one list (local and online together, as on the "Müzik üret" page; music 3), its settings and the music prompt
    /// form.
    /// </summary>
    Model = 16,
}
