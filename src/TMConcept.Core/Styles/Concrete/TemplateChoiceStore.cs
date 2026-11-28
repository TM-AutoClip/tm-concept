using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Profiles;
using TMConcept.Core.Render;

namespace TMConcept.Core.Styles;

/// <summary>
/// The profile's template (<see cref="TemplateChoice"/>, kind <see cref="ProfileChoiceKind.Template"/>; S1, 28 Nov 2026). A damaged value is
/// logged and reads as none chosen.
/// </summary>
public sealed class TemplateChoiceStore(IProfileChoiceRows rows, ILogger<TemplateChoiceStore> logger) : ProfileChoiceStoreBase<TemplateChoice>(rows, logger)
{
    /// <inheritdoc />
    protected override ProfileChoiceKind Kind => ProfileChoiceKind.Template;

    /// <inheritdoc />
    protected override JsonTypeInfo<TemplateChoice> Json => CoreJsonContext.Default.TemplateChoice;

    /// <inheritdoc />
    protected override TemplateChoice Empty() => new();
}
