namespace TMConcept.Engines.Processes;

/// <summary>A child process the guard tracks for its caller; disposing it takes the process off the tracked set (once).</summary>
internal interface IChildAdoption : IDisposable
{
    /// <summary>Whether the process was already taken off the tracked set.</summary>
    bool Released { get; }
}
