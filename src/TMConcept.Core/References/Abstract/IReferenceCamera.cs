namespace TMConcept.Core.References;

/// <summary>The read side of <see cref="ReferenceCamera"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IReferenceCamera
{
    /// <summary>See <see cref="ReferenceCamera.Share"/>.</summary>
    double Share { get; }

    /// <summary>See <see cref="ReferenceCamera.Direction"/>.</summary>
    CameraDirection Direction { get; }

    /// <summary>See <see cref="ReferenceCamera.Ease"/>.</summary>
    EaseShape Ease { get; }
}
