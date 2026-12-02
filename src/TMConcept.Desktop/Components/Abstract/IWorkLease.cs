namespace TMConcept.Desktop.Components;

/// <summary>
/// A running install held by <see cref="IComponentWorkGate.Install"/> (code layout 4, 0.1.87): disposing it ends the install, once.
/// </summary>
public interface IWorkLease : IDisposable
{
}
