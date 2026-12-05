using TMConcept.Core.AppOllama;
using TMConcept.Core.Models;
using TMConcept.Engines.Images;

namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="RemoteCatalog"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IRemoteCatalog
{
    /// <summary>See <see cref="RemoteCatalog.Date"/>.</summary>
    string Date { get; }

    /// <summary>See <see cref="RemoteCatalog.Models"/>.</summary>
    IReadOnlyList<CatalogModel> Models { get; }

    /// <summary>See <see cref="RemoteCatalog.Images"/>.</summary>
    IReadOnlyList<LocalImageModel> Images { get; }

    /// <summary>See <see cref="RemoteCatalog.Ollama"/>.</summary>
    IReadOnlyList<AppModelInfo> Ollama { get; }

    /// <summary>See <see cref="RemoteCatalog.Digests"/>.</summary>
    IReadOnlyDictionary<string, string> Digests { get; }

    /// <summary>See <see cref="RemoteCatalog.Ignored"/>.</summary>
    int Ignored { get; }

    /// <summary>See <see cref="RemoteCatalog.Skipped"/>.</summary>
    int Skipped { get; }

    /// <summary>See <see cref="RemoteCatalog.Retired"/>.</summary>
    IReadOnlyList<string> Retired { get; }

    /// <summary>See <see cref="RemoteCatalog.Count"/>.</summary>
    int Count { get; }
}
