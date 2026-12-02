using TMConcept.Core.Tools;

namespace TMConcept.Speech.Python;

/// <summary>A Python voice of the course project's engines.</summary>
public interface IPythonVoice
{
    /// <summary>The voice's code.</summary>
    string Code { get; }

    /// <summary>The name shown.</summary>
    string Name { get; }

    /// <summary>Its environment's key.</summary>
    string Environment { get; }

    /// <summary>Its pinned files.</summary>
    IReadOnlyList<ToolArchive> Files { get; }

    /// <summary>Its languages.</summary>
    IReadOnlyList<string> Languages { get; }

    /// <summary>Whether it copies a voice.</summary>
    bool CopiesVoice { get; }
}
