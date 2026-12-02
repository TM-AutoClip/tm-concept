using TMConcept.Core.Tools;

namespace TMConcept.Engines.Images;

/// <summary>A file of a Hugging Face repository pinned to a commit, with its download.</summary>
public interface IHuggingFaceFile
{
    /// <summary>The repository ("owner/name").</summary>
    string Repository { get; }

    /// <summary>The commit (40 lower-case hex characters).</summary>
    string Commit { get; }

    /// <summary>The file's path in the repository.</summary>
    string File { get; }

    /// <summary>The download: the file's address at the commit with its SHA-256 and size.</summary>
    ToolArchive Archive { get; }
}
