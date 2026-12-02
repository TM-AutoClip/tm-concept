using TMConcept.Core.Endpoints;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// A server found on this computer (Ollama, LM Studio) and not saved yet, with its line for Settings → API keys (a row view model; a record in
/// the Model folder until 0.1.87, B26).
/// </summary>
public sealed class DetectedServerViewModel(DetectedServer server, string label) : ViewModelBase
{
    /// <summary>The server.</summary>
    public DetectedServer Server { get; } = server;

    /// <summary>Its line.</summary>
    public string Label { get; } = label;
}
