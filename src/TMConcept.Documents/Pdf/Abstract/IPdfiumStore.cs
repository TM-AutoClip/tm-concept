using TMConcept.Core.Tools;

namespace TMConcept.Documents.Pdf;

/// <summary>The pinned PDFium build in the tools folder (0.1.27; 0.1.83: its users see only this contract).</summary>
public interface IPdfiumStore : IToolFolder
{
    /// <summary>Whether there is a build for this computer.</summary>
    bool Supported { get; }

    /// <summary>The archive for this computer; null when there is none.</summary>
    ToolArchive? Archive { get; }

    /// <summary>The library file.</summary>
    string LibraryFile { get; }
}
