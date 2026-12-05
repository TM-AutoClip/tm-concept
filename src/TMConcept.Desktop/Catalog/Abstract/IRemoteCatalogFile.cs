namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="RemoteCatalogFile"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IRemoteCatalogFile
{
    /// <summary>See <see cref="RemoteCatalogFile.Schema"/>.</summary>
    int Schema { get; }

    /// <summary>See <see cref="RemoteCatalogFile.Date"/>.</summary>
    string Date { get; }

    /// <summary>See <see cref="RemoteCatalogFile.MinApp"/>.</summary>
    string MinApp { get; }

    /// <summary>See <see cref="RemoteCatalogFile.Providers"/>.</summary>
    List<RemoteProviderModel>? Providers { get; }

    /// <summary>See <see cref="RemoteCatalogFile.Images"/>.</summary>
    List<RemoteImageModel>? Images { get; }

    /// <summary>See <see cref="RemoteCatalogFile.Ollama"/>.</summary>
    List<RemoteOllamaModel>? Ollama { get; }

    /// <summary>See <see cref="RemoteCatalogFile.Retired"/>.</summary>
    List<RemoteRetiredModel>? Retired { get; }
}
