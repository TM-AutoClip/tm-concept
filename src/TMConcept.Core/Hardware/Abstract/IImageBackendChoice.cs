namespace TMConcept.Core.Hardware;

/// <summary>The read side of <see cref="ImageBackendChoice"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IImageBackendChoice
{
    /// <summary>The build.</summary>
    ImageBackend Backend { get; }

    /// <summary>The user's setting it came from.</summary>
    ImageAcceleration Setting { get; }

    /// <summary>The graphics card it runs on (its memory sets the memory flags); null on the processor.</summary>
    GpuAdapter? Device { get; }
}
