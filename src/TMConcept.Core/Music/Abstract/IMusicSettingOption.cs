namespace TMConcept.Core.Music;

/// <summary>The read side of <see cref="MusicSettingOption"/> (music 1).</summary>
public interface IMusicSettingOption
{
    /// <summary>The value passed to the model (invariant text).</summary>
    string Value { get; }

    /// <summary>What is shown: a text key (<c>music.setting.…</c>) when <see cref="Translated"/>, otherwise the text itself ("C Major", "4/4").</summary>
    string Label { get; }

    /// <summary>Whether <see cref="Label"/> is a text key of the language files.</summary>
    bool Translated { get; }
}
