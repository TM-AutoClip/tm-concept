namespace TMConcept.Desktop.Catalog;

/// <summary>
/// What this computer has for the local models (0.1.80, B6b of the slowness report): the image build chosen now and the graphics cards, read
/// once for every model picker instead of once per picker and load (the concepts and the video pickers each looked again on a profile
/// change). Read again when the image acceleration setting changes or a component was installed (<see cref="Refresh"/>); the graphics cards
/// themselves are read once per run (a new driver is seen after a restart, as before).
/// </summary>
public interface IHardwareSnapshotProvider
{
    /// <summary>The snapshot, read off the window's thread the first time (native calls; on Linux maybe a short nvidia-smi run).</summary>
    Task<HardwareSnapshot> GetAsync();

    /// <summary>Forgets the snapshot: the next <see cref="GetAsync"/> reads it again (after an install).</summary>
    void Refresh();
}
