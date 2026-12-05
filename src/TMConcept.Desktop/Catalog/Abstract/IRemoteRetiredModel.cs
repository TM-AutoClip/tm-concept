namespace TMConcept.Desktop.Catalog;

/// <summary>The read side of <see cref="RemoteRetiredModel"/> (every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IRemoteRetiredModel
{
    /// <summary>See <see cref="RemoteRetiredModel.Provider"/>.</summary>
    string Provider { get; }

    /// <summary>See <see cref="RemoteRetiredModel.Id"/>.</summary>
    string Id { get; }
}
