namespace TMConcept.Core.Components;

/// <summary>The read side of <see cref="InstallPlan"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IInstallPlan
{
    /// <summary>See <see cref="InstallPlan.Missing"/>.</summary>
    IReadOnlyList<IComponent> Missing { get; }

    /// <summary>See <see cref="InstallPlan.Downloads"/>.</summary>
    IReadOnlyList<ComponentDownload> Downloads { get; }

    /// <summary>See <see cref="InstallPlan.Unsupported"/>.</summary>
    IReadOnlyList<IComponent> Unsupported { get; }

    /// <summary>Nothing to do.</summary>
    bool Empty { get; }

    /// <summary>About how many bytes are downloaded.</summary>
    long TotalBytes { get; }
}
