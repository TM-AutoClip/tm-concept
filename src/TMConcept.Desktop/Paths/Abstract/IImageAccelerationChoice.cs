using TMConcept.Core.Hardware;

namespace TMConcept.Desktop.Paths;

/// <summary>The image acceleration setting as the settings page reads and changes it (group audit "kod düzeni", 0.1.95).</summary>
public interface IImageAccelerationChoice : IImageAccelerationSetting
{
    /// <summary>Stores a new setting (used from the next image).</summary>
    void Change(ImageAcceleration value);
}
