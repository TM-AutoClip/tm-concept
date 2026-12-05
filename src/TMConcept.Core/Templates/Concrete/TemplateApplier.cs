using TMConcept.Core.Profiles;

namespace TMConcept.Core.Templates;

/// <summary>
/// Copies a template's texts into a profile in the profile's content language (the template is not changed). Plan 0.1.90: both target lengths,
/// each kept inside its shape's limit (<see cref="Frames.IFrameShape.SecondsMax"/>).
/// </summary>
public sealed class TemplateApplier(Frames.IFrameShapeCatalog frames) : ITemplateApplier
{
    /// <summary>Fills name, concept, content kind, format and both target lengths; the speech settings and images of the profile stay.</summary>
    public void Apply(ChannelTemplate template, Profile profile)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(profile);
        profile.Name = Pick(template.ChannelName, profile.ContentLanguage);
        profile.ConceptText = Pick(template.Concept, profile.ContentLanguage);
        profile.ContentKind = template.ContentKind;
        profile.Format = template.Format == "horizontal" ? VideoFormat.Horizontal : VideoFormat.Vertical;
        profile.TargetSecondsVertical = Math.Clamp(template.TargetSecondsVertical, ProfileLimits.SecondsMin, frames.Of(VideoFormat.Vertical).SecondsMax);
        profile.TargetSecondsHorizontal = Math.Clamp(template.TargetSecondsHorizontal, ProfileLimits.SecondsMin, frames.Of(VideoFormat.Horizontal).SecondsMax);
        profile.TemplateId = template.Id;
    }

    /// <summary>The text in a language (English when the language is unknown).</summary>
    public string Pick(LocalizedText text, string language)
    {
        ArgumentNullException.ThrowIfNull(text);
        return language == ContentLanguages.Turkish ? text.Tr : text.En;
    }

    /// <summary>The list in a language.</summary>
    public IReadOnlyList<string> Pick(LocalizedList list, string language)
    {
        ArgumentNullException.ThrowIfNull(list);
        return language == ContentLanguages.Turkish ? list.Tr : list.En;
    }
}
