namespace TMConcept.Engines.Images;

/// <summary>
/// Every local image model the app offers: the built-in ones (<see cref="IBuiltInImageModels"/>, always, unchanged) and those the
/// repository's model catalog added (0.1.26, checked by the desktop app's remote catalog reader and added once at start, before anything
/// reads the list). An id that exists already is never replaced, so the built-in list is the floor. One instance for the app (0.1.84: a
/// service from the container instead of the static <c>LocalImageModelSet</c>; the same rules).
/// </summary>
public sealed class LocalImageCatalog(IBuiltInImageModels builtIn) : ILocalImageCatalog
{
    private readonly Lock _gate = new();
    private volatile IReadOnlyList<LocalImageModel> _all = (builtIn ?? throw new ArgumentNullException(nameof(builtIn))).Models;

    /// <inheritdoc />
    public IReadOnlyList<LocalImageModel> All => _all;

    /// <inheritdoc />
    public int Add(IEnumerable<LocalImageModel> models)
    {
        ArgumentNullException.ThrowIfNull(models);
        lock (_gate)
        {
            var added = models.Where(m => _all.All(e => e.Id != m.Id)).DistinctBy(m => m.Id).ToList();
            if (added.Count > 0)
            {
                _all = [.. _all, .. added];
            }

            return added.Count;
        }
    }

    /// <inheritdoc />
    public LocalImageModel? Find(string id) => _all.FirstOrDefault(m => m.Id == id);
}
