using TMConcept.Core.Tools;

namespace TMConcept.Documents.Ocr;

/// <summary>The app's local OCR for scanned pages: its model files and the recogniser made from them.</summary>
public interface ILocalOcrEngine : IToolFolder
{
    /// <summary>Its model files that are not installed yet.</summary>
    IReadOnlyList<ToolArchive> Missing { get; }

    /// <summary>A recogniser over the installed models.</summary>
    PaddleOcrRecognizer Create();
}
