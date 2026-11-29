namespace TMConcept.Core.Speech;

/// <summary>
/// How far a plan may miss its tempo's targets (F9, 0.1.42). The targets themselves are each tempo's (<see cref="ITempoProfile.Target"/>,
/// S6 of the code layout report: ours, after the "something changes every 2–3 s" of a lively video and ReelMimic's ease families).
/// </summary>
public static class NarrationTempoTargets
{
    /// <summary>A plan is found below a target when it reaches less than this share of it (tight) …</summary>
    public const double Shortfall = 0.5;

    /// <summary>… and above it when it has more than this many times its changes (relaxed).</summary>
    public const double Excess = 2;
}
