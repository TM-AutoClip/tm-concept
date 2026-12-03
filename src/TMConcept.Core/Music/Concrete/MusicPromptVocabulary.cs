namespace TMConcept.Core.Music;

/// <summary>
/// The music prompt form's choices (music 2; <see cref="IMusicPromptVocabulary"/>). The words are the plain English terms the models'
/// documentation uses (MusicGen's and MAGNeT's descriptions, Lyria's and ElevenLabs' prompt guides, SongGeneration's description tags, ACE-Step's
/// caption dimensions); the tempo ranges are the usual tempo of each style (ACE-Step's tutorial: slow 60-80, mid 90-120, fast 130-180 BPM),
/// a guide for a model, never a rule. Texts on screen: <c>music.genre.*</c>, <c>music.mood.*</c>, <c>music.instrument.*</c>,
/// <c>music.vocal.*</c>, <c>music.structure.*</c>.
/// </summary>
public sealed class MusicPromptVocabulary : IMusicPromptVocabulary
{
    private static readonly string[] Tonics = ["C", "C#", "D", "Eb", "E", "F", "F#", "G", "Ab", "A", "Bb", "B"];

    /// <inheritdoc />
    public IReadOnlyList<IMusicGenre> Genres { get; } =
    [
        Family("ambient", "ambient", 60, 90, Sub("dark ambient", "dark_ambient"), Sub("drone", "drone"), Sub("space ambient", "space_ambient")),
        Family("cinematic", "cinematic", 70, 110, Sub("orchestral", "orchestral"), Sub("epic trailer music", "epic_trailer", 80, 100),
            Sub("documentary underscore", "underscore", 70, 100), Sub("suspense score", "suspense", 60, 100)),
        Family("classical", "classical", 60, 120, Sub("solo piano", "solo_piano"), Sub("string quartet", "string_quartet"), Sub("baroque", "baroque", 80, 120)),
        Family("electronic", "electronic", 110, 130, Sub("house", "house", 118, 128), Sub("techno", "techno", 125, 140), Sub("synthwave", "synthwave", 80, 118),
            Sub("drum and bass", "drum_and_bass", 160, 180), Sub("downtempo", "downtempo", 80, 110), Sub("EDM", "edm", 124, 130)),
        Family("hip hop", "hip_hop", 85, 100, Sub("lo-fi hip hop", "lofi", 70, 90), Sub("boom bap", "boom_bap", 85, 95), Sub("trap", "trap", 130, 150)),
        Family("pop", "pop", 100, 130, Sub("synth-pop", "synth_pop"), Sub("indie pop", "indie_pop"), Sub("dance pop", "dance_pop", 115, 130), Sub("ballad", "ballad", 60, 80)),
        Family("rock", "rock", 110, 140, Sub("indie rock", "indie_rock"), Sub("hard rock", "hard_rock"), Sub("post-rock", "post_rock", 70, 120), Sub("punk", "punk", 150, 190)),
        Family("metal", "metal", 100, 160, Sub("heavy metal", "heavy_metal"), Sub("symphonic metal", "symphonic_metal")),
        Family("jazz", "jazz", 80, 140, Sub("smooth jazz", "smooth_jazz", 70, 100), Sub("swing", "swing", 120, 180), Sub("jazz-funk", "jazz_funk", 95, 115),
            Sub("bossa nova", "bossa_nova", 110, 140)),
        Family("funk", "funk", 95, 120, Sub("disco", "disco", 110, 130), Sub("soul", "soul", 70, 100), Sub("R&B", "rnb", 60, 90)),
        Family("folk", "folk", 80, 120, Sub("acoustic folk", "acoustic_folk"), Sub("celtic folk", "celtic_folk"), Sub("country", "country", 90, 120)),
        Family("world music", "world", 80, 120, Sub("Turkish folk music", "turkish_folk"), Sub("Ottoman classical music", "ottoman", 60, 100),
            Sub("Middle Eastern", "middle_eastern"), Sub("flamenco", "flamenco", 100, 140), Sub("latin", "latin", 90, 130), Sub("African", "african", 100, 130)),
        Family("reggae", "reggae", 60, 90),
    ];

    /// <inheritdoc />
    public IReadOnlyList<IMusicWord> Moods { get; } = Words("music.mood.",
        "calm", "uplifting", "epic", "dark", "mysterious", "playful", "tense", "sad", "energetic", "romantic", "nostalgic", "dreamy", "hopeful", "aggressive");

    /// <inheritdoc />
    public IReadOnlyList<IMusicWord> Instruments { get; } =
    [
        Word("piano", "music.instrument.piano"), Word("strings", "music.instrument.strings"), Word("synthesizer", "music.instrument.synth"),
        Word("acoustic guitar", "music.instrument.acoustic_guitar"), Word("electric guitar", "music.instrument.electric_guitar"), Word("bass", "music.instrument.bass"),
        Word("drums", "music.instrument.drums"), Word("percussion", "music.instrument.percussion"), Word("choir", "music.instrument.choir"),
        Word("brass", "music.instrument.brass"), Word("flute", "music.instrument.flute"), Word("violin", "music.instrument.violin"), Word("cello", "music.instrument.cello"),
        Word("harp", "music.instrument.harp"), Word("organ", "music.instrument.organ"), Word("Rhodes electric piano", "music.instrument.rhodes"),
        Word("808 bass", "music.instrument.bass808"), Word("oud", "music.instrument.oud"), Word("ney flute", "music.instrument.ney"),
        Word("baglama (Turkish saz)", "music.instrument.baglama"), Word("qanun", "music.instrument.kanun"), Word("darbuka", "music.instrument.darbuka"),
        Word("duduk", "music.instrument.duduk"),
    ];

    /// <inheritdoc />
    public IReadOnlyList<IMusicWord> Vocals { get; } =
    [
        Word("female vocal", "music.vocal.female"), Word("male vocal", "music.vocal.male"), Word("male and female duet", "music.vocal.duet"),
        Word("choir", "music.vocal.choir"),
    ];

    /// <inheritdoc />
    public IReadOnlyList<IMusicWord> Structures { get; } =
    [
        Word("intro, verse, chorus, verse, chorus, outro", "music.structure.song"), Word("slow build to a climax", "music.structure.build"),
        Word("intro, build-up, drop, outro", "music.structure.drop"), Word("calm start, rising middle, soft ending", "music.structure.arc"),
        Word("steady and loopable, no big changes", "music.structure.loop"),
    ];

    /// <inheritdoc />
    public IReadOnlyList<IMusicWord> Keys { get; } = [.. Tonics.SelectMany(t => new[] { new MusicWord(t + " major"), new MusicWord(t + " minor") })];

    /// <inheritdoc />
    public IMusicGenre? Genre(string word)
    {
        ArgumentNullException.ThrowIfNull(word);
        return Genres.SelectMany(g => g.Subgenres.Prepend(g)).FirstOrDefault(g => string.Equals(g.Word, word.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static MusicGenre Family(string word, string key, int min, int max, params MusicGenre[] subgenres) =>
        new(word, "music.genre." + key, min, max) { Subgenres = subgenres };

    // A subgenre without its own range keeps its genre's (0 here: the form falls back to the genre's range).
    private static MusicGenre Sub(string word, string key, int min = 0, int max = 0) => new(word, "music.genre." + key, min, max);

    private static MusicWord Word(string word, string key) => new(word, key);

    private static MusicWord[] Words(string prefix, params string[] words) => [.. words.Select(w => new MusicWord(w, prefix + w))];
}
