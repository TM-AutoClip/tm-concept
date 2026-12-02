namespace TMConcept.Core.Chat;

/// <summary>
/// A progress that hands every report on at once, on the thread that reports (<see cref="ForwardProgress{T}"/>; code layout 3: also the one
/// forwarding progress of the app's own Ollama pulls, which had a private copy of it).
/// </summary>
public interface IForwardProgress<in T> : IProgress<T>;
