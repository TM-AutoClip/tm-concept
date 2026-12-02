using TMConcept.Core.Templates;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="TemplateOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface ITemplateOption
{
    /// <summary>See <see cref="TemplateOption.Template"/>.</summary>
    ChannelTemplate Template { get; }

    /// <summary>See <see cref="TemplateOption.Label"/>.</summary>
    string Label { get; }
}
