using Microsoft.Extensions.Logging;

namespace TMConcept.Core.Endpoints;

/// <summary>The contract of <see cref="LocalServerSync"/> (code layout 3: every service of Core is bound to an interface and reached through it).</summary>
public interface ILocalServerSync
{
    /// <summary>
    /// Looks for the servers when the last look is older than <see cref="Interval"/> (or <paramref name="force"/>); returns how many servers
    /// were added. A failure is logged and adds nothing (the pickers still load).
    /// </summary>
    Task<int> SyncAsync(bool force, CancellationToken cancellationToken);
}
