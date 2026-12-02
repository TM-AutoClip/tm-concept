namespace TMConcept.Core.Documents;

/// <summary>The read side of <see cref="PageRecognition"/> (code layout 3: every record and data class of Core is bound to a contract of its own).</summary>
public interface IPageRecognition
{
    /// <summary>See <see cref="PageRecognition.Text"/>.</summary>
    string Text { get; }

    /// <summary>See <see cref="PageRecognition.Failed"/>.</summary>
    bool Failed { get; }
}
