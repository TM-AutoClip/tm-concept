namespace TMConcept.Core.Music;

/// <summary>One value of a choice setting (music 1).</summary>
/// <param name="Value">The value passed to the model (invariant text).</param>
/// <param name="Label">What is shown: a text key when <paramref name="Translated"/>, otherwise the text itself.</param>
/// <param name="Translated">Whether <paramref name="Label"/> is a text key of the language files.</param>
public sealed record MusicSettingOption(string Value, string Label, bool Translated = false) : IMusicSettingOption;
