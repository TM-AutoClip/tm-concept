using TMConcept.Core.Engines;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="EngineOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IEngineOption
{
    /// <summary>See <see cref="EngineOption.Kind"/>.</summary>
    EngineKind Kind { get; }

    /// <summary>See <see cref="EngineOption.Label"/>.</summary>
    string Label { get; }
}
