namespace TMConcept.Core.Hardware;

/// <summary>The read side of <see cref="GpuAdapter"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IGpuAdapter
{
    /// <summary>Its maker.</summary>
    GpuVendor Vendor { get; }

    /// <summary>Its name as the driver reports it (no serial number).</summary>
    string Name { get; }

    /// <summary>Its own (dedicated) memory in bytes; null when it could not be read.</summary>
    long? VideoMemoryBytes { get; }

    /// <summary>/// Where the card is found again for a live memory reading (<see cref="IVramProbe"/>): on Windows its adapter LUID as the performance counter /// names it (<c>luid_0x00000000_0x0000d1a2</c>, lower case), on Linux its sysfs device folder (<c>/sys/class/drm/card1/device</c>); empty when /// the source that listed it gives none. ///</summary>
    string Key { get; }
}
