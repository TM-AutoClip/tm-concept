namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="RemoteImageModel"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IRemoteImageModel
{
    /// <summary>See <see cref="RemoteImageModel.Engine"/>.</summary>
    string Engine { get; }

    /// <summary>See <see cref="RemoteImageModel.Id"/>.</summary>
    string Id { get; }

    /// <summary>See <see cref="RemoteImageModel.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="RemoteImageModel.Family"/>.</summary>
    string Family { get; }

    /// <summary>See <see cref="RemoteImageModel.Steps"/>.</summary>
    int Steps { get; }

    /// <summary>See <see cref="RemoteImageModel.CfgScale"/>.</summary>
    double CfgScale { get; }

    /// <summary>See <see cref="RemoteImageModel.Sampler"/>.</summary>
    string Sampler { get; }

    /// <summary>See <see cref="RemoteImageModel.Scheduler"/>.</summary>
    string? Scheduler { get; }

    /// <summary>See <see cref="RemoteImageModel.FlowShift"/>.</summary>
    double? FlowShift { get; }

    /// <summary>See <see cref="RemoteImageModel.MaxPixels"/>.</summary>
    long MaxPixels { get; }

    /// <summary>See <see cref="RemoteImageModel.NegativePrompt"/>.</summary>
    string NegativePrompt { get; }

    /// <summary>See <see cref="RemoteImageModel.License"/>.</summary>
    string License { get; }

    /// <summary>See <see cref="RemoteImageModel.LicenseUse"/>.</summary>
    string LicenseUse { get; }

    /// <summary>See <see cref="RemoteImageModel.LicenseUrl"/>.</summary>
    string LicenseUrl { get; }

    /// <summary>See <see cref="RemoteImageModel.Tier"/>.</summary>
    int Tier { get; }

    /// <summary>See <see cref="RemoteImageModel.MinSdCppBuild"/>.</summary>
    int MinSdCppBuild { get; }

    /// <summary>See <see cref="RemoteImageModel.Files"/>.</summary>
    List<RemoteImageFile>? Files { get; }
}
