using TMConcept.Core.Hardware;

namespace TMConcept.Desktop.Acceleration;

/// <summary>
/// The settings' words by their language keys (<see cref="IAccelerationNames"/>): the key of a value is its name in lower case under the
/// setting's prefix (settings.image_acceleration.cuda …, settings.ocr_acceleration.processor …), so a new value needs only its two texts; a
/// subclass reads the texts and writes the detected line.
/// </summary>
public abstract class AccelerationNamesBase : IAccelerationNames
{
    private const string ImagePrefix = "settings.image_acceleration.";

    private const string OcrPrefix = "settings.ocr_acceleration.";

    /// <inheritdoc />
    public string Of(ImageAcceleration value) => Text(ImagePrefix + Lower(value));

    /// <inheritdoc />
    public string Of(ImageBackend backend) => Text(ImagePrefix + Lower(backend));

    /// <inheritdoc />
    public string Of(OcrAcceleration value) => Text(OcrPrefix + Lower(value));

    /// <inheritdoc />
    public abstract string Detected(ImageBackendChoice choice);

    /// <summary>The text of <paramref name="key"/> in the interface language.</summary>
    protected abstract string Text(string key);

    // Enum names are ASCII: the invariant lower case is the key part (Cuda → cuda, Processor → processor).
    private static string Lower(Enum value) => value.ToString().ToLowerInvariant();
}
