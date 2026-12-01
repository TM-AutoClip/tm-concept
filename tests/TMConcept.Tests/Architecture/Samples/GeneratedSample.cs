using System.CodeDom.Compiler;

namespace TMConcept.Tests.Architecture.Samples;

/// <summary>Tool-made (by its attribute): no rule looks at it.</summary>
[GeneratedCode("sample-tool", "1.0")]
public sealed class GeneratedSample
{
    /// <summary>A constructor a rule would otherwise flag.</summary>
    public GeneratedSample(ISampleContract? contract = null) => Contract = contract;

    /// <summary>The contract.</summary>
    public ISampleContract? Contract { get; }
}
