namespace TMConcept.Desktop.Catalog;

/// <summary>What <see cref="RemoteCatalogReader"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IRemoteCatalogReader
{
    /// <summary>Checks <paramref name="json"/> for an app of version <paramref name="appVersion"/>.</summary>
    RemoteCatalog Read(string json, string appVersion);
}
