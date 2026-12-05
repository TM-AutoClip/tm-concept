namespace TMConcept.Core.Covers;

/// <summary>
/// "Make the cover from the choices and write it into the record" (plan 0.1.94), shared by the video step (<see cref="Videos.CoverVideoStep"/>)
/// and "Kapağı yeniden üret" (<see cref="ICoverRemaker"/>): both choices are resolved (with their keys), <see cref="ICoverMaker"/> makes the
/// cover at the video's own shape, and the record gets the cover and what it paid in one write (<see cref="Videos.IVideoStore.SetCoverAsync"/>);
/// the record in memory follows (cover path, state, total, exactness). What differs between the callers is in the order: what it is written
/// from and what the record keeps when no cover is made.
/// </summary>
public interface ICoverProduction
{
    /// <summary>
    /// Makes the cover of <paramref name="order"/>. Any failure (also a cancel) throws after the record got <see cref="ICoverOrder.KeptPath"/>
    /// and <see cref="ICoverOrder.KeptState"/> and what was paid (the caller decides what the failure means).
    /// </summary>
    Task MakeAsync(CoverOrder order, CancellationToken cancellationToken);
}
