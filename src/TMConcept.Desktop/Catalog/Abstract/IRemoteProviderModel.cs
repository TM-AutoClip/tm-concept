namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="RemoteProviderModel"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IRemoteProviderModel
{
    /// <summary>See <see cref="RemoteProviderModel.Provider"/>.</summary>
    string Provider { get; }

    /// <summary>See <see cref="RemoteProviderModel.Id"/>.</summary>
    string Id { get; }

    /// <summary>See <see cref="RemoteProviderModel.Name"/>.</summary>
    string Name { get; }

    /// <summary>See <see cref="RemoteProviderModel.Capabilities"/>.</summary>
    string Capabilities { get; }

    /// <summary>See <see cref="RemoteProviderModel.ContextTokens"/>.</summary>
    long ContextTokens { get; }

    /// <summary>See <see cref="RemoteProviderModel.MaxOutputTokens"/>.</summary>
    int MaxOutputTokens { get; }

    /// <summary>See <see cref="RemoteProviderModel.Efforts"/>.</summary>
    List<string>? Efforts { get; }

    /// <summary>See <see cref="RemoteProviderModel.InputUsd"/>.</summary>
    decimal InputUsd { get; }

    /// <summary>See <see cref="RemoteProviderModel.OutputUsd"/>.</summary>
    decimal OutputUsd { get; }

    /// <summary>See <see cref="RemoteProviderModel.CacheReadUsd"/>.</summary>
    decimal CacheReadUsd { get; }

    /// <summary>See <see cref="RemoteProviderModel.ImageUsd"/>.</summary>
    decimal ImageUsd { get; }

    /// <summary>See <see cref="RemoteProviderModel.SpeechUsdPerMillionCharacters"/>.</summary>
    decimal SpeechUsdPerMillionCharacters { get; }

    /// <summary>See <see cref="RemoteProviderModel.RetiresOn"/>.</summary>
    string RetiresOn { get; }

    /// <summary>See <see cref="RemoteProviderModel.Terms"/>.</summary>
    string Terms { get; }

    /// <summary>See <see cref="RemoteProviderModel.FreeTier"/>.</summary>
    bool FreeTier { get; }
}
