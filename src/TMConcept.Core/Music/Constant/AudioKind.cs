namespace TMConcept.Core.Music;

/// <summary>
/// What a sound generator makes (S8 of the code layout report, 29 Nov 2026: one generator contract for music and sound effects, Karar 6a).
/// Flags: a generator that makes both (AudioLDM 2 and ElevenLabs can) says so once. Today every generator makes music only; the sound
/// effects step adds the generators (and their catalog entries) that declare <see cref="Effect"/>, without a second generator stack.
/// </summary>
[Flags]
public enum AudioKind
{
    /// <summary>Nothing (never asked for).</summary>
    None = 0,

    /// <summary>A piece of music.</summary>
    Music = 1,

    /// <summary>A sound effect.</summary>
    Effect = 2,
}
