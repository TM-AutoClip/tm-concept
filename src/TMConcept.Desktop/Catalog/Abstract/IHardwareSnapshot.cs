using TMConcept.Core.Hardware;
using TMConcept.Core.Music;

namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="HardwareSnapshot"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IHardwareSnapshot
{
    /// <summary>See <see cref="HardwareSnapshot.Images"/>.</summary>
    ImageBackendChoice? Images { get; }

    /// <summary>See <see cref="HardwareSnapshot.SpeechCards"/>.</summary>
    GpuReport? SpeechCards { get; }

    /// <summary>See <see cref="HardwareSnapshot.AppCards"/>.</summary>
    GpuReport? AppCards { get; }

    /// <summary>See <see cref="HardwareSnapshot.Music"/>.</summary>
    LocalMusicCard? Music { get; }

    /// <summary>Only the parts a page uses (0.1.80, B6b: the snapshot is read once for every page; a page without the step sees no verdict).</summary>
    HardwareSnapshot For(bool images, bool speech, bool appModels);
}
