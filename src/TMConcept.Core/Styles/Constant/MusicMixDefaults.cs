namespace TMConcept.Core.Styles;

/// <summary>
/// The music mix (0.1.44, C3 + F4). The timing follows ReelMimic's tried values (Apache-2.0; numbers only, no code): narration parts closer
/// than <see cref="MergeGapMs"/> are one part, so the music does not rise in a breath between sentences; under narration the music goes down
/// over <see cref="AttackMs"/> before the narration starts and comes back over <see cref="ReleaseMs"/> after it ends. Music 3 (3 Dec 2026,
/// TODO "video sayfası müziği" (4): "Düzey dB ve kısma öntanımı 50"): the ducking is a share of the music's level, 0–100 %, the default
/// <see cref="DuckPercent"/> 50 (the music under narration plays at half its level: −6 dB; with the default level −6 dB it is about
/// −12 dB, 0.25×). Until music 3 it was −12 dB (0.25× of the level, about −18 dB under a voice). The level stays in dB. The level, the
/// ducking and the fade-out are the profile's music settings; the times are fixed.
/// </summary>
public static class MusicMixDefaults
{
    /// <summary>The music's level where nobody speaks (dB; 0 = the file as it is).</summary>
    public const double LevelDb = -6;

    /// <summary>How much lower the music is under narration (a share of its level: 50 % = half, −6 dB; 0 = not lowered, 100 = silent).</summary>
    public const double DuckPercent = 50;

    /// <summary>The fade-out at the end of the video (seconds).</summary>
    public const double FadeOutSeconds = 2;

    /// <summary>Narration parts closer than this are joined (a breath between sentences does not lift the music).</summary>
    public const int MergeGapMs = 600;

    /// <summary>The music goes down over this before the narration starts.</summary>
    public const int AttackMs = 150;

    /// <summary>The music comes back over this after the narration ends.</summary>
    public const int ReleaseMs = 400;

    /// <summary>Lowest level the editor allows (dB).</summary>
    public const double MinLevelDb = -40;

    /// <summary>Highest level the editor allows (dB).</summary>
    public const double MaxLevelDb = 0;

    /// <summary>Deepest ducking the editor allows (%: the music is silent under narration).</summary>
    public const double MaxDuckPercent = 100;

    /// <summary>Longest fade-out the editor allows (seconds).</summary>
    public const double MaxFadeOutSeconds = 10;

    /// <summary>Longest attribution text kept.</summary>
    public const int AttributionMax = 500;
}
