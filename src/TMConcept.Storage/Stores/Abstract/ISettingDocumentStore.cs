namespace TMConcept.Storage.Stores;

/// <summary>A store that keeps one JSON document per settings key (<see cref="SettingDocumentStoreBase"/>).</summary>
public interface ISettingDocumentStore
{
    /// <summary>Whether its writes are told to the pages that keep settings (a cache the pages do not show says no).</summary>
    bool AnnouncesWrites { get; }
}
