namespace TMConcept.Core.Styles;

/// <summary>
/// The template a profile's videos use (S1, 28 Nov 2026, the developer: template choice per profile, like every other video choice; before it
/// was one choice for the whole computer). Kept with <see cref="Profiles.IProfileChoiceStore{T}"/>; videos never point at it, each takes a
/// copy when it starts (<see cref="VideoSettings"/>).
/// </summary>
public sealed class TemplateChoice : ITemplateChoice
{
    /// <summary>The template's id; null = none chosen (nothing is produced until one is).</summary>
    public Guid? TemplateId { get; set; }
}
