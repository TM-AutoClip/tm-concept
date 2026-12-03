namespace TMConcept.Core.Music;

/// <summary>
/// The plain description (music 2; <see cref="DescriptionMusicPromptStyleBase"/>): the tempo in the text, the words (none of these models
/// sings) and the negative prompt in their own fields. MusicGen, MAGNeT (their training texts carried the tempo and key), AudioLDM 2 and
/// DiffRhythm.
/// </summary>
public sealed class DescriptionMusicPromptStyle : DescriptionMusicPromptStyleBase;
