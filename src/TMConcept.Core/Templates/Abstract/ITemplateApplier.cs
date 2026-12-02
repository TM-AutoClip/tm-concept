using TMConcept.Core.Profiles;

namespace TMConcept.Core.Templates;

/// <summary>The contract of <see cref="TemplateApplier"/> (code layout 3, 0.1.86: was a static class; now a service of the app's container).</summary>
public interface ITemplateApplier
{
    /// <summary>Fills name, concept, content kind, format and target length; the speech settings and images of the profile stay.</summary>
    void Apply(ChannelTemplate template, Profile profile);

    /// <summary>The text in a language (English when the language is unknown).</summary>
    string Pick(LocalizedText text, string language);

    /// <summary>The list in a language.</summary>
    IReadOnlyList<string> Pick(LocalizedList list, string language);
}
