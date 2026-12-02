namespace TMConcept.Core.Hardware;

/// <summary>The read side of <see cref="CudaDetails"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface ICudaDetails
{
    /// <summary>See <see cref="CudaDetails.DriverVersion"/>.</summary>
    int DriverVersion { get; }

    /// <summary>See <see cref="CudaDetails.ComputeCapability"/>.</summary>
    int ComputeCapability { get; }
}
