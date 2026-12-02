using System.Text.Json.Serialization;
using TMConcept.Core.Engines;

namespace TMConcept.Core.Models;

/// <summary>The read side of <see cref="StepOptions"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IStepOptions
{
    /// <summary>Effort level (empty = "Automatic": no effort parameter is sent, the provider's default applies).</summary>
    string Effort { get; }

    /// <summary>Most output tokens (0 = the step's default).</summary>
    int MaxOutputTokens { get; }

    /// <summary>The video engine (video code step).</summary>
    EngineKind Engine { get; }

    /// <summary>The voice of the narration step (empty = the engine's first voice).</summary>
    string Voice { get; }

    /// <summary>Speech speed of the narration step (1 = normal).</summary>
    double Speed { get; }
}
