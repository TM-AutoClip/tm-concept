using TMConcept.Core.Models;

namespace TMConcept.Core.Pipeline;

/// <summary>The read side of <see cref="PipelineStep"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IPipelineStep
{
    /// <summary>See <see cref="PipelineStep.Code"/>.</summary>
    string Code { get; }

    /// <summary>See <see cref="PipelineStep.Capability"/>.</summary>
    ModelCapability Capability { get; }

    /// <summary>See <see cref="PipelineStep.Recommended"/>.</summary>
    IReadOnlyList<string> Recommended { get; }

    /// <summary>See <see cref="PipelineStep.Optional"/>.</summary>
    bool Optional { get; }
}
