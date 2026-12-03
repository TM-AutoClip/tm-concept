namespace TMConcept.Core.Music;

/// <summary>
/// The numbers of generated music (0.1.46, C5; plan §3 "Konsepte özel üretim"). Music 1 (2 Dec 2026, the developer: "60 sn seçiliyken 20 sn
/// üretip bırakıyor … video hattı 60 sn beklerken 20 sn almamalı"; plan K21): a length longer than the model makes at once is made in pieces
/// joined by a cross-fade (<see cref="IMusicLengthPlanner"/>), up to <see cref="MaxSeconds"/>; the bed planner (F8, <see cref="MusicBedPlanner"/>)
/// loops a piece only beyond that or when the model's pieces are not joined (a whole paid song).
/// </summary>
public static class MusicGenerationRules
{
    /// <summary>The shortest piece asked for (rakkase's plan accepts 10–600 s; ElevenLabs 3–600 s).</summary>
    public const int MinSeconds = 10;

    /// <summary>
    /// The longest piece asked for (music 1: the longest video, <see cref="Profiles.ProfileLimits.SecondsMax"/>; 120 until then, and a longer
    /// video looped it). The music page offers up to this too.
    /// </summary>
    public const int MaxSeconds = Profiles.ProfileLimits.SecondsMax;

    /// <summary>
    /// The cross-fade between two pieces of one length (music 1, seconds; plan K21's 1–2 s; triangular, as the bed's loop copies).
    /// </summary>
    public const double CrossfadeSeconds = 2;

    /// <summary>The fade at the end of a joined piece, cut to the asked length (music 1, seconds).</summary>
    public const double EndFadeSeconds = 1;

    /// <summary>How much shorter than asked a made piece may be before a free model makes another one (music 1, seconds).</summary>
    public const double ShortSeconds = 1;

    /// <summary>
    /// The most pieces of one length (music 1): the planned ones and those a free model adds when it made less than asked; a model that keeps
    /// returning almost nothing stops there with what it made.
    /// </summary>
    public const int MaxPieces = 64;

    /// <summary>A whole-song model's length when it is billed per piece and its length is only asked for in the prompt (Lyria 3.5).</summary>
    public const int SongSeconds = 120;

    /// <summary>The local model's install on disk (rakkase's measurement: about 23 GB, the weights about 6.4 GB of it).</summary>
    public const long LocalInstallBytes = 23_000_000_000;

    /// <summary>The local model's weights (22 files, their sizes added up from rakkase's pinned list).</summary>
    public const long LocalWeightBytes = 6_381_794_138;

    /// <summary>The most characters of a prompt (rakkase's caption limit is 256 tokens; the online models take this easily).</summary>
    public const int MaxPromptCharacters = 600;

    /// <summary>The most characters of a song's words (28 Nov 2026, the models that sing them: SongGeneration, YuE).</summary>
    public const int MaxLyricsCharacters = 3000;

    /// <summary>The seed of a piece when nothing else gives one.</summary>
    public const int DefaultSeed = 1987;

    /// <summary>The folder of a run's work folder the piece is made in.</summary>
    public const string WorkFolder = "music-generated";

    /// <summary>The work folder of the music page's pieces (under the app's work folder; removed after each piece).</summary>
    public const string MakeWorkFolder = "music-make";

    /// <summary>How often a running local music piece writes a line to the log (0.1.59: time so far and the script's last line).</summary>
    public static readonly TimeSpan Heartbeat = TimeSpan.FromSeconds(60);

    /// <summary>
    /// The step of a local piece's progress that goes to the log (0.1.61: percent of a stage; the screen takes every line, up to one a second).
    /// </summary>
    public const int ProgressLogPercent = 10;

    /// <summary>The length a piece on the music page starts with (seconds).</summary>
    public const int DefaultSeconds = 60;

    /// <summary>The most words of a piece's name taken from its prompt.</summary>
    public const int TitleWords = 8;

    /// <summary>The most characters of a piece's name taken from its prompt.</summary>
    public const int TitleCharacters = 60;

    /// <summary>
    /// The most characters of the video's title in the name of a piece a video made (music 3, TODO "video sayfası müziği" (5): "hangi video
    /// (kısa) + müziğin teması"), cut at a word.
    /// </summary>
    public const int VideoTitleCharacters = 32;

    /// <summary>The most characters of a piece's theme in its name (music 3), cut at a word.</summary>
    public const int ThemeCharacters = 40;

    /// <summary>Between the video's short title and the theme in the name of a piece a video made (music 3).</summary>
    public const string TitleSeparator = " — ";

    /// <summary>
    /// The integrated loudness every made piece is levelled to (music 5, 3 Dec 2026; EBU R128 / ITU-R BS.1770, LUFS) by one linear gain
    /// (<see cref="IMusicLevel"/>, <see cref="IMusicGain"/>). Until music 5 every script set its own level (DiffRhythm's peak at full scale ≈
    /// −12 LUFS, MAGNeT −14 LUFS, AudioLDM 2 as made, −20 to −22 LUFS on the developer's two pieces). −18 LUFS sits under a narration and
    /// lifts AudioLDM 2 by only 2–4 dB; the video's own level and ducking (<see cref="Styles.MusicMixDefaults"/>) apply on top.
    /// </summary>
    public const double LevelLufs = -18;

    /// <summary>
    /// The highest true peak a levelled piece may reach (dBTP, 4× oversampled as BS.1770 measures it): the gain is lowered rather than the
    /// piece limited or clipped, so a levelled piece never goes over full scale when it is resampled or encoded (AAC) later.
    /// </summary>
    public const double LevelCeilingDbtp = -1;

    /// <summary>
    /// The most a quiet piece is lifted (dB). The developer heard hiss in quiet pieces lifted to full scale ("kısık üretilip yükseltiliyor"):
    /// lifting raises the model's own noise with the music. A piece that needs more than this was made very quiet (measured on a fixture:
    /// DiffRhythm's peak normalisation lifted a −30 LUFS piece by 18 dB and its noise from −78 to −60 dBFS); it is lifted this much and no more.
    /// </summary>
    public const double LevelMaxLiftDb = 12;

    /// <summary>
    /// The levelled piece's sample rate: the video's (the joiner, the bed and the mux then never resample it again; music 5 measured up to
    /// three resamplings of one AudioLDM 2 piece before).
    /// </summary>
    public const int LevelSampleRate = 48_000;

    /// <summary>
    /// ffmpeg's resampler settings for a made piece (music 5): a longer, steeper filter than its default. Measured on a 16 kHz tone upsampled
    /// to 48 kHz (AudioLDM 2's rate): at 7 kHz the default left its image 40 dB under the tone (audible fizz above 8 kHz), these 121 dB;
    /// at 5 kHz 101 → 137 dB. ffmpeg's own resampler, so every ffmpeg the app may use has it (soxr is not in every build).
    /// </summary>
    public const string ResamplerOptions = "filter_size=64:phase_shift=12:cutoff=0.95:kaiser_beta=12";

    /// <summary>The levelled piece's file name in the request's folder (FLAC, 24 bits: no rounding to 16 bits before the video's mix).</summary>
    public const string LevelledName = "levelled.flac";

    /// <summary>The work folder of "Sesi temizle" (music 5; one folder per run inside it, removed when the run ends).</summary>
    public const string CleanWorkFolder = "music-clean";

    /// <summary>The cleaned copy's file name in its run's folder (24-bit FLAC) before it moves into Müziklerim.</summary>
    public const string CleanedName = "cleaned.flac";
}
