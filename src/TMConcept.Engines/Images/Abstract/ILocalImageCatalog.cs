namespace TMConcept.Engines.Images;

/// <summary>
/// Every local image model the app offers: the built-in ones (always, unchanged) and those the repository's model catalog added (checked by
/// the desktop app's remote catalog reader and added once at start, before anything reads the list).
/// </summary>
public interface ILocalImageCatalog
{
    /// <summary>The built-in models, then the added ones.</summary>
    IReadOnlyList<LocalImageModel> All { get; }

    /// <summary>Adds the models whose id is new; returns how many were added.</summary>
    int Add(IEnumerable<LocalImageModel> models);

    /// <summary>The model of <paramref name="id"/>; null when the app does not offer it.</summary>
    LocalImageModel? Find(string id);
}
