namespace TMConcept.Core.Models;

/// <summary>An open unattended scope of <see cref="IMemoryShortfallScope.Begin"/>: disposing it restores the scope before.</summary>
public interface IUnattendedScope : IDisposable;
