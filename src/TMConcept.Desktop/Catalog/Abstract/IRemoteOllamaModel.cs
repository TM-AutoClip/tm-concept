namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="RemoteOllamaModel"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IRemoteOllamaModel
{
    /// <summary>See <see cref="RemoteOllamaModel.Tag"/>.</summary>
    string Tag { get; }

    /// <summary>See <see cref="RemoteOllamaModel.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="RemoteOllamaModel.Family"/>.</summary>
    string Family { get; }

    /// <summary>See <see cref="RemoteOllamaModel.Bytes"/>.</summary>
    long Bytes { get; }

    /// <summary>See <see cref="RemoteOllamaModel.ContextTokens"/>.</summary>
    long ContextTokens { get; }

    /// <summary>See <see cref="RemoteOllamaModel.TrainedContextTokens"/>.</summary>
    long TrainedContextTokens { get; }

    /// <summary>See <see cref="RemoteOllamaModel.KvBytesPerToken"/>.</summary>
    long KvBytesPerToken { get; }

    /// <summary>See <see cref="RemoteOllamaModel.Vision"/>.</summary>
    bool Vision { get; }

    /// <summary>See <see cref="RemoteOllamaModel.CanThink"/>.</summary>
    bool CanThink { get; }

    /// <summary>See <see cref="RemoteOllamaModel.License"/>.</summary>
    string License { get; }

    /// <summary>See <see cref="RemoteOllamaModel.LicenseUse"/>.</summary>
    string LicenseUse { get; }

    /// <summary>See <see cref="RemoteOllamaModel.LicenseUrl"/>.</summary>
    string LicenseUrl { get; }

    /// <summary>See <see cref="RemoteOllamaModel.SourceUrl"/>.</summary>
    string SourceUrl { get; }

    /// <summary>See <see cref="RemoteOllamaModel.ManifestDigest"/>.</summary>
    string ManifestDigest { get; }
}
