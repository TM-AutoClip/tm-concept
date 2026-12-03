namespace TMConcept.Core.Styles;

/// <summary>
/// Where a template's background music comes from (0.1.44, C3; <see cref="VideoMusic.Source"/>). Stored as a number. Only
/// <see cref="Off"/>, <see cref="OwnFile"/>, (0.1.45) <see cref="Library"/>, (0.1.46, C5) generated music and (0.1.54) <see cref="MyMusic"/>. Each value has its own handler
/// (S2, 28 Nov 2026: <see cref="Music.IMusicSourceHandler"/>, in DI); nothing branches on the value itself. A new value goes at the end.
/// </summary>
public enum MusicSource
{
    /// <summary>No music (the default; the video sounds as before 0.1.44).</summary>
    Off = 0,

    /// <summary>A track of the app's ready library (C4, 0.1.45): chosen by the concept, picked by the user, or picked from an Openverse search.</summary>
    Library = 1,

    /// <summary>
    /// Music made for the video by a music model (0.1.46, C5), local or online: music 3 (3 Dec 2026, TODO "video sayfası müziği" (4)) made
    /// the two sources one, with the one model list of the "Müzik üret" page (the local and online models are no longer separated). The
    /// number 3 (the online models' source until music 3) is never given again; the Version0192 data step carried its choices here.
    /// </summary>
    Generate = 2,

    /// <summary>A file the user chose ("Kendi dosyam"); its licence is the user's responsibility.</summary>
    OwnFile = 4,

    /// <summary>
    /// A track of the user's own music collection ("Müziklerim", 0.1.54): pieces made on the "Müzik üret" page and files the user added there
    /// (<see cref="Music.IMyMusic"/>).
    /// </summary>
    MyMusic = 5,
}
