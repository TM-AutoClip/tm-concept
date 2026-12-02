using TMConcept.Core.Hardware;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Acceleration;

/// <inheritdoc cref="IAccelerationNames" />
public sealed class AccelerationNames(IAppText text) : AccelerationNamesBase
{
    /// <inheritdoc />
    public override string Detected(ImageBackendChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var card = choice.Device is { } device
            ? device.Name + " · " + (device.VideoMemoryBytes is { } bytes
                ? Math.Round(bytes / (1024.0 * 1024 * 1024), 1).ToString("0.#", text.Culture) + " GB"
                : text["settings.image_acceleration.memory_unknown"])
            : text["settings.image_acceleration.no_card"];
        return text.Format("settings.image_acceleration.detected", card, Of(choice.Backend));
    }

    /// <inheritdoc />
    protected override string Text(string key) => text[key];
}
