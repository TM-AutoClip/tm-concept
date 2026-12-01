using TMConcept.Core.Hardware;

namespace TMConcept.Desktop.Catalog;

/// <summary>
/// The kept snapshot of <see cref="IHardwareSnapshotProvider"/>: read once (one read for callers that ask at the same time), again when the
/// image acceleration setting is not the one it was read for, after <see cref="Refresh"/>, or when the last read failed.
/// </summary>
public abstract class HardwareSnapshotProviderBase(IImageAccelerationSetting setting) : IHardwareSnapshotProvider
{
    private readonly Lock _lock = new();
    private Task<HardwareSnapshot>? _snapshot;
    private ImageAcceleration _readFor;

    /// <inheritdoc />
    public Task<HardwareSnapshot> GetAsync()
    {
        var wanted = setting.Value;
        lock (_lock)
        {
            if (_snapshot is null || _snapshot.IsFaulted || _readFor != wanted)
            {
                _readFor = wanted;
                _snapshot = Task.Run(Read);
            }

            return _snapshot;
        }
    }

    /// <inheritdoc />
    public void Refresh()
    {
        lock (_lock)
        {
            _snapshot = null;
        }
    }

    /// <summary>Reads the snapshot (on the thread pool).</summary>
    protected abstract HardwareSnapshot Read();
}
