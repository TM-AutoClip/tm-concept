namespace TMConcept.Core.Profiles;

/// <summary>
/// The kinds of a profile's video page choices kept in their own table (S1, 28 Nov 2026; <see cref="IProfileChoiceStore{T}"/>). Stored as
/// numbers: a new kind goes to the end.
/// </summary>
public enum ProfileChoiceKind
{
    /// <summary>The template the profile's videos use (<see cref="Styles.TemplateChoice"/>).</summary>
    Template = 0,

    /// <summary>The look: drawing style, motion, finishing layer (<see cref="Styles.VideoLook"/>).</summary>
    Look = 1,

    /// <summary>The background music and reference video (<see cref="Styles.VideoMedia"/>).</summary>
    Media = 2,
}
