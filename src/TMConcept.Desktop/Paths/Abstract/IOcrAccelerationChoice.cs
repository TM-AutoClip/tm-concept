using TMConcept.Core.Hardware;

namespace TMConcept.Desktop.Paths;

/// <summary>The reading (OCR) acceleration setting as the settings page reads and changes it (group audit "kod düzeni", 0.1.95).</summary>
public interface IOcrAccelerationChoice : IOcrAccelerationSetting
{
    /// <summary>Stores a new setting (used from the next page).</summary>
    void Change(OcrAcceleration value);
}
