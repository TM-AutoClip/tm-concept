using TMConcept.Core.Documents;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="PageEngine"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IPageEngine
{
    /// <summary>See <see cref="PageEngine.Recognizer"/>.</summary>
    IPageTextRecognizer Recognizer { get; }

    /// <summary>See <see cref="PageEngine.Vision"/>.</summary>
    VisionPageRecognizer? Vision { get; }

    /// <summary>See <see cref="PageEngine.Name"/>.</summary>
    string Name { get; }
}
