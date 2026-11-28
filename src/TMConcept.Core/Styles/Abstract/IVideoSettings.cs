namespace TMConcept.Core.Styles;

/// <summary>
/// Every choice that changes a video (S1, 28 Nov 2026): the template's identity and production, the profile's look, music and tempo. Readers
/// that need only a part take the narrow interface (<see cref="IIdentitySettings"/>, <see cref="ILookSettings"/>, <see cref="IMusicSettings"/>,
/// <see cref="ITempoSettings"/>, <see cref="IProductionSettings"/>) and never know whether a value came from the template, the profile or the
/// video's own run. The only implementation is the frozen <see cref="VideoSettings"/> of <see cref="IVideoSettingsProvider"/>.
/// </summary>
public interface IVideoSettings : IIdentitySettings, ILookSettings, IMusicSettings, ITempoSettings, IProductionSettings
{
    /// <summary>The id of the template the settings were taken from (for the log).</summary>
    Guid TemplateId { get; }
}
