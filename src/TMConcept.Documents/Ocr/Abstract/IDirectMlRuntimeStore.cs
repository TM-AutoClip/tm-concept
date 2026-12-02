using TMConcept.Core.Tools;

namespace TMConcept.Documents.Ocr;

/// <summary>The pinned DirectML build of ONNX Runtime for the OCR on the graphics card (0.1.27; 0.1.83: its users see only this contract).</summary>
public interface IDirectMlRuntimeStore : IToolFolder
{
    /// <summary>Whether this computer can use it (Windows x64 with a graphics card).</summary>
    bool Supported { get; }

    /// <summary>Its files that are not installed yet.</summary>
    IReadOnlyList<ZipEntryArchive> Missing { get; }
}
